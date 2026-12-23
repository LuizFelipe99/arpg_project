using Godot;

namespace ArpgBase.Accounts;

public partial class OnlineLink : Node
{
    private const double SendIntervalSeconds = 1d;
    private const double RetryIntervalSeconds = 4d;

    private static readonly TimeSpan FinalSendTimeout = TimeSpan.FromSeconds(6);

    private readonly ConnectionNotice _notice = new();
    private readonly AccountApi _api;

    private double _nextSendCountdown;
    private Task? _sending;
    private bool _isClosed;

    public OnlineLink(AccountApi api, string accountName, OnlineSaveStore saves)
    {
        _api = api;
        AccountName = accountName;
        Saves = saves;
        Name = "OnlineLink";
        ProcessMode = ProcessModeEnum.Always;
    }

    public event Action<string>? SessionLost;

    public string AccountName { get; }
    public OnlineSaveStore Saves { get; }
    public bool IsDisconnected { get; private set; }

    public override void _Ready()
    {
        AddChild(_notice);
        GetTree().AutoAcceptQuit = false;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            RequestQuit();
        }
    }

    public override void _Process(double delta)
    {
        _nextSendCountdown -= delta;
        if (_isClosed || _nextSendCountdown > 0d || _sending is { IsCompleted: false })
        {
            return;
        }

        _nextSendCountdown = SendIntervalSeconds;
        _sending = SendChangesAsync();
    }

    public override void _ExitTree()
    {
        GetTree().AutoAcceptQuit = true;
        if (_isClosed)
        {
            return;
        }

        _isClosed = true;
        SendFinalChanges();
    }

    public void RequestQuit()
    {
        if (!IsDisconnected || !Saves.HasUnsentChanges)
        {
            GetTree().Quit();
            return;
        }

        ConfirmLosingChanges(() => GetTree().Quit());
    }

    public async Task SignOutAsync()
    {
        if (_sending is { IsCompleted: false } sending)
        {
            await sending;
        }

        _sending = SendChangesAsync();
        await _sending;
        if (!IsDisconnected)
        {
            await _api.SignOutAsync();
        }
    }

    public void Close()
    {
        _isClosed = true;
        QueueFree();
    }

    private async Task SendChangesAsync()
    {
        if (_isClosed || Saves.TakeBatch() is not { } batch)
        {
            return;
        }

        var result = await _api.StoreSavesAsync(batch);
        if (_isClosed)
        {
            return;
        }

        if (result.Content is { } receipt)
        {
            Saves.ConfirmBatch(receipt);
            ShowConnection();
            return;
        }

        HandleFailure(result.Failure!);
    }

    private void HandleFailure(ApiFailure failure)
    {
        if (failure.Kind == ApiFailureKind.Unreachable)
        {
            IsDisconnected = true;
            _nextSendCountdown = RetryIntervalSeconds;
            _notice.ShowDisconnected();
            return;
        }

        _isClosed = true;
        SessionLost?.Invoke(failure.Message);
    }

    private void ShowConnection()
    {
        if (!IsDisconnected)
        {
            return;
        }

        IsDisconnected = false;
        _notice.ShowReconnected();
    }

    private void SendFinalChanges()
    {
        var finalSending = Task.Run(async () =>
        {
            while (Saves.TakeBatch() is { } batch)
            {
                var result = await _api.StoreSavesAsync(batch);
                if (result.Content is not { } receipt)
                {
                    return;
                }

                Saves.ConfirmBatch(receipt);
            }
        });
        finalSending.Wait(FinalSendTimeout);
    }

    private void ConfirmLosingChanges(Action confirmed)
    {
        var dialog = new ConfirmationDialog
        {
            Title = "Sem conexão",
            DialogText = "O servidor não está respondendo.\nSe sair agora, o que você fez desde a queda se perde.",
            OkButtonText = "Sair assim mesmo",
            CancelButtonText = "Esperar",
            ProcessMode = ProcessModeEnum.Always
        };
        dialog.Confirmed += confirmed;
        dialog.VisibilityChanged += () =>
        {
            if (!dialog.Visible)
            {
                dialog.QueueFree();
            }
        };
        _notice.AddChild(dialog);
        _notice.Visible = true;
        dialog.PopupCentered();
        dialog.GetCancelButton().GrabFocus();
    }
}
