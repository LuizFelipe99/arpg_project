using ArpgBase.Actions;
using ArpgBase.Core;
using Godot;

namespace ArpgBase.Accounts;

public partial class OnlineLink : Node
{
    private const double SaveIntervalSeconds = 1d;
    private const double LootIntervalSeconds = 0.25d;
    private const double RetryIntervalSeconds = 4d;
    private const double PatienceSeconds = 0.7d;
    private const int LootSourcesPerRequest = 100;

    private static readonly TimeSpan FinalSendTimeout = TimeSpan.FromSeconds(6);

    private readonly ConnectionNotice _notice = new();
    private readonly AccountApi _api;

    private readonly Queue<PendingRequest> _playerRequests = [];
    private readonly List<PendingLoot> _pendingLoot = [];

    private PendingRequest? _current;
    private ILiveAccount? _liveAccount;
    private GameCatalog? _catalog;
    private double _saveCountdown;
    private double _lootCountdown;
    private double _retryCountdown;
    private double _waitingSeconds;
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
    public bool WouldLoseChanges => IsDisconnected && HasUnsentWork;
    public bool IsBusy => _current?.IsRequestedByPlayer == true || _playerRequests.Count > 0;
    public bool HasUnsentWork =>
        _current is not null || _playerRequests.Count > 0 || _pendingLoot.Count > 0 || Saves.HasUnsentChanges;

    public override void _Ready()
    {
        AddChild(_notice);
        GetTree().AutoAcceptQuit = false;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest && _liveAccount is null)
        {
            RequestQuit();
        }
    }

    public override void _Process(double delta)
    {
        _saveCountdown -= delta;
        _lootCountdown -= delta;
        _retryCountdown -= delta;
        ReportSlowReply(delta);
        if (_isClosed || _retryCountdown > 0d || _sending is { IsCompleted: false })
        {
            return;
        }

        _sending = SendNextAsync();
    }

    public void Attach(ILiveAccount account)
    {
        _liveAccount = account;
    }

    public void Detach(ILiveAccount account)
    {
        if (_liveAccount == account)
        {
            _liveAccount = null;
        }
    }

    public OnlineMarket OpenMarket(GameCatalog catalog) => new(_api, catalog);

    public GlobalChat OpenChat(Guid characterId) => new(_api, characterId);

    public Task<ActionOutcome> RunAsync(Guid? characterId, GameAction action)
    {
        var completion = new TaskCompletionSource<ActionOutcome>();
        _playerRequests.Enqueue(new PendingRequest(_liveAccount, characterId, action, completion.SetResult));
        return completion.Task;
    }

    public void Collect(Guid characterId, LootSource source, Action<LootBundle> deliver)
    {
        _pendingLoot.Add(new PendingLoot(characterId, source, deliver, _liveAccount));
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
        if (!WouldLoseChanges)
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

        while (!IsDisconnected && !_isClosed && HasUnsentWork)
        {
            _saveCountdown = 0d;
            _lootCountdown = 0d;
            _sending = SendNextAsync();
            await _sending;
        }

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

    private async Task SendNextAsync()
    {
        _current ??= PrepareNext();
        if (_current?.Request is not { } request)
        {
            return;
        }

        var result = await _api.RunAsync(request);
        if (_isClosed)
        {
            return;
        }

        if (result.Content is { } reply)
        {
            ShowConnection();
            Finish(_current, reply);
            return;
        }

        HandleFailure(result.Failure!);
    }

    private PendingRequest? PrepareNext()
    {
        if (MustProveDeedsFirst())
        {
            return CreateRequest(TakeLoot(), false);
        }

        if (_playerRequests.TryDequeue(out var playerRequest))
        {
            _liveAccount?.SaveEverything();
            _saveCountdown = SaveIntervalSeconds;
            return CreateRequest(playerRequest);
        }

        var isSaveDue = _saveCountdown <= 0d && Saves.HasUnsentChanges;
        var isLootDue = _lootCountdown <= 0d && _pendingLoot.Count > 0;
        if (!isSaveDue && !isLootDue)
        {
            return null;
        }

        if (isSaveDue)
        {
            _saveCountdown = SaveIntervalSeconds;
        }

        if (!isLootDue)
        {
            return CreateRequest(new PendingRequest(_liveAccount, null, null, _ => { }));
        }

        _lootCountdown = LootIntervalSeconds;
        return CreateRequest(TakeLoot(), isSaveDue);
    }

    private bool MustProveDeedsFirst()
    {
        return _pendingLoot.Count > 0
            && _playerRequests.TryPeek(out var nextRequest)
            && nextRequest.Action is CompleteContract or ClaimQuest;
    }

    private PendingRequest CreateRequest(PendingRequest pending, bool includesChanges = true)
    {
        return pending with { Request = Saves.TakeRequest(pending.CharacterId, pending.Action, includesChanges) };
    }

    private PendingRequest TakeLoot()
    {
        var (characterId, _, _, owner) = _pendingLoot[0];
        var loot = _pendingLoot
            .Take(LootSourcesPerRequest)
            .TakeWhile(entry => entry.CharacterId == characterId && entry.Owner == owner)
            .ToList();
        _pendingLoot.RemoveRange(0, loot.Count);
        return new PendingRequest(
            owner,
            characterId,
            new CollectLoot(loot.Select(entry => entry.Source).ToList()),
            outcome =>
            {
                foreach (var (entry, bundle) in loot.Zip(outcome.Loot))
                {
                    entry.Deliver(bundle);
                }
            });
    }

    private void Finish(PendingRequest finished, ActionReply reply)
    {
        _current = null;
        Saves.Confirm(reply);
        ApplyChange(finished, reply);
        if (finished.Owner == _liveAccount)
        {
            finished.Complete(Saves.ReadOutcome(reply));
        }
    }

    private void ApplyChange(PendingRequest finished, ActionReply reply)
    {
        if (finished.CharacterId is not { } characterId || Saves.ReadChange(reply) is not { } change)
        {
            return;
        }

        if (_liveAccount?.CharacterId == characterId)
        {
            _liveAccount.Apply(change);
            return;
        }

        Saves.Apply(change, characterId, _catalog ??= new GameCatalog());
    }

    private void ReportSlowReply(double delta)
    {
        if (!IsBusy)
        {
            if (_waitingSeconds >= PatienceSeconds && !IsDisconnected)
            {
                _notice.HideWaiting();
            }

            _waitingSeconds = 0d;
            return;
        }

        var wasPatient = _waitingSeconds < PatienceSeconds;
        _waitingSeconds += delta;
        if (wasPatient && _waitingSeconds >= PatienceSeconds && !IsDisconnected)
        {
            _notice.ShowWaiting();
        }
    }

    private void HandleFailure(ApiFailure failure)
    {
        if (failure.Kind == ApiFailureKind.Unreachable)
        {
            IsDisconnected = true;
            _retryCountdown = RetryIntervalSeconds;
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
        if (_pendingLoot.Count > 0 || _current is { IsRequestedByPlayer: true } or { Action: CollectLoot })
        {
            _catalog ??= new GameCatalog();
        }

        Task.Run(SendRemainingAsync).Wait(FinalSendTimeout);
    }

    private async Task SendRemainingAsync()
    {
        while ((_current ??= TakeRemaining()) is { Request: { } request } remaining)
        {
            var result = await _api.RunAsync(request);
            if (result.Content is not { } reply)
            {
                return;
            }

            _current = null;
            Saves.Confirm(reply);
            ApplyChange(remaining, reply);
        }
    }

    private PendingRequest? TakeRemaining()
    {
        if (_pendingLoot.Count > 0)
        {
            return CreateRequest(TakeLoot());
        }

        return Saves.HasUnsentChanges ? CreateRequest(new PendingRequest(null, null, null, _ => { })) : null;
    }

    private void ConfirmLosingChanges(Action confirmed)
    {
        var dialog = new ConfirmationDialog
        {
            Title = Localize("Sem conexão"),
            DialogText = Localize("O servidor não está respondendo.\nSe sair agora, o que você fez desde a queda se perde."),
            OkButtonText = Localize("Sair assim mesmo"),
            CancelButtonText = Localize("Esperar"),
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
