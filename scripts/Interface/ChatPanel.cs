using ArpgBase.Accounts;
using ArpgBase.Chat;
using ArpgBase.Online;
using Godot;

namespace ArpgBase.Interface;

public partial class ChatPanel : PanelContainer
{
    private const string OpenAction = "open_chat";
    private const double VisibleSeconds = 10d;
    private const double FadeSeconds = 0.8d;
    private const int MaximumEntries = 100;
    private const int FontSize = 13;
    private const float PanelWidth = 304f;
    private const float PanelHeight = 190f;
    private const float LeftMargin = 12f;
    private const float BottomMargin = 78f;

    private static readonly Color RoomColor = new(0.6f, 0.85f, 1f);
    private static readonly Color GlobalColor = new(1f, 0.82f, 0.45f);
    private static readonly Color NoticeColor = new(0.75f, 0.75f, 0.78f);
    private static readonly Color BackgroundColor = new(0.04f, 0.03f, 0.07f, 0.82f);

    private readonly StyleBoxFlat _background = new()
    {
        ContentMarginLeft = 8f,
        ContentMarginTop = 6f,
        ContentMarginRight = 8f,
        ContentMarginBottom = 6f
    };

    private readonly RichTextLabel _feed = new()
    {
        ScrollFollowing = true,
        SizeFlagsVertical = SizeFlags.ExpandFill,
        VerticalAlignment = VerticalAlignment.Bottom
    };

    private readonly HBoxContainer _inputRow = new() { Visible = false };
    private readonly Button _scopeButton = new() { FocusMode = FocusModeEnum.None };
    private readonly LineEdit _input = new()
    {
        MaxLength = ChatText.MaximumLength,
        SizeFlagsHorizontal = SizeFlags.ExpandFill
    };

    private readonly CancellationTokenSource _listening = new();
    private readonly ChatPace _roomPace = new();

    private GameRoom _room = null!;
    private GlobalChat? _global;
    private string _characterName = string.Empty;
    private Func<bool> _isBlocked = null!;
    private Tween? _fadeTween;
    private bool _prefersGlobal;

    private bool IsOpen => _inputRow.Visible;
    private bool IsWritingToGlobal => _global is not null && (_prefersGlobal || !_room.IsOpen);

    public void Initialize(GameRoom room, GlobalChat? global, string characterName, Func<bool> isBlocked)
    {
        _room = room;
        _global = global;
        _characterName = characterName;
        _isBlocked = isBlocked;
        BuildContent();
        room.Chat.MessageReceived += ShowRoomMessage;
        room.Changed += RefreshScope;
        if (global is null)
        {
            return;
        }

        global.MessageReceived += ShowGlobalMessage;
        _ = global.ListenAsync(_listening.Token);
    }

    public override void _ExitTree()
    {
        _listening.Cancel();
        _room.Chat.MessageReceived -= ShowRoomMessage;
        _room.Changed -= RefreshScope;
        if (_global is not null)
        {
            _global.MessageReceived -= ShowGlobalMessage;
        }
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (!IsOpen)
        {
            return;
        }

        if (inputEvent is InputEventMouseButton { Pressed: true } && !GetGlobalRect().HasPoint(GetGlobalMousePosition()))
        {
            Close();
            return;
        }

        if (inputEvent.IsActionPressed("close_windows"))
        {
            Close();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (inputEvent is InputEventKey { Pressed: true, PhysicalKeycode: Key.Tab })
        {
            SwitchScope();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (IsOpen || _isBlocked() || !inputEvent.IsActionPressed(OpenAction))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        Open();
    }

    private void BuildContent()
    {
        AnchorTop = AnchorBottom = 1f;
        OffsetLeft = LeftMargin;
        OffsetRight = LeftMargin + PanelWidth;
        OffsetTop = -BottomMargin - PanelHeight;
        OffsetBottom = -BottomMargin;
        Modulate = Colors.Transparent;
        AddThemeStyleboxOverride("panel", _background);
        _feed.AddThemeFontSizeOverride("normal_font_size", FontSize);
        _feed.AddThemeColorOverride("font_outline_color", Colors.Black);
        _feed.AddThemeConstantOverride("outline_size", 4);
        _input.AddThemeFontSizeOverride("font_size", FontSize);
        _scopeButton.AddThemeFontSizeOverride("font_size", FontSize);
        _scopeButton.Pressed += SwitchScope;
        _input.TextSubmitted += Submit;
        _inputRow.AddChild(_scopeButton);
        _inputRow.AddChild(_input);
        var content = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        content.AddChild(_feed);
        content.AddChild(_inputRow);
        AddChild(content);
        ApplyOpenState(false);
        RefreshScope();
    }

    private void Open()
    {
        if (_global is null && !_room.IsOpen)
        {
            ShowNotice(Localize("Para conversar, entre em uma sala (P) ou jogue no modo online."));
            return;
        }

        ApplyOpenState(true);
        RefreshScope();
        Reveal();
        _input.GrabFocus();
        _input.Edit();
    }

    private void Close()
    {
        _input.Clear();
        _input.ReleaseFocus();
        ApplyOpenState(false);
        Reveal();
    }

    private void ApplyOpenState(bool isOpen)
    {
        _inputRow.Visible = isOpen;
        _background.BgColor = isOpen ? BackgroundColor : Colors.Transparent;
        MouseFilter = isOpen ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
        _feed.MouseFilter = MouseFilter;
        _feed.ScrollActive = isOpen;
        _feed.ScrollToLine(Math.Max(0, _feed.GetLineCount() - 1));
    }

    private void SwitchScope()
    {
        if (_global is null || !_room.IsOpen)
        {
            return;
        }

        _prefersGlobal = !_prefersGlobal;
        RefreshScope();
    }

    private void RefreshScope()
    {
        if (IsOpen && _global is null && !_room.IsOpen)
        {
            Close();
            return;
        }

        var color = IsWritingToGlobal ? GlobalColor : RoomColor;
        _scopeButton.Text = IsWritingToGlobal ? Localize("Global") : Localize("Sala");
        _scopeButton.AddThemeColorOverride("font_color", color);
        _scopeButton.TooltipText = Localize("Tab: trocar entre Sala e Global");
        _input.PlaceholderText = IsWritingToGlobal
            ? Localize("Falar com todos que estão online")
            : Localize("Falar com a sala");
    }

    private void Submit(string draft)
    {
        var isWritingToGlobal = IsWritingToGlobal;
        var text = ChatText.Clean(draft);
        Close();
        if (text is null)
        {
            return;
        }

        if (isWritingToGlobal)
        {
            _ = SendToEveryoneAsync(text);
            return;
        }

        SendToRoom(text);
    }

    private void SendToRoom(string text)
    {
        if (!_roomPace.TrySend(DateTimeOffset.UtcNow))
        {
            ShowNotice(Localize("Espere um pouco antes de mandar outra mensagem."));
            return;
        }

        _room.Chat.Send(_characterName, text);
    }

    private async Task SendToEveryoneAsync(string text)
    {
        var result = await _global!.SendAsync(text);
        if (_listening.IsCancellationRequested || result.Failure is not { } failure)
        {
            return;
        }

        ShowNotice(failure.Message);
    }

    private void ShowRoomMessage(string sender, string text)
    {
        AddMessage(Localize("Sala"), RoomColor, sender, text);
        Reveal();
    }

    private void ShowGlobalMessage(ChatMessageDocument message, bool isHistory)
    {
        AddMessage(Localize("Global"), GlobalColor, message.Sender, message.Text);
        if (!isHistory)
        {
            Reveal();
        }
    }

    private void ShowNotice(string text)
    {
        StartEntry();
        AddColoredText(text, NoticeColor);
        Reveal();
    }

    private void AddMessage(string scopeName, Color scopeColor, string sender, string text)
    {
        StartEntry();
        AddColoredText($"[{scopeName}] {sender}: ", scopeColor);
        AddColoredText(text, Colors.White);
    }

    private void StartEntry()
    {
        if (_feed.GetTotalCharacterCount() > 0)
        {
            _feed.Newline();
        }

        while (_feed.GetParagraphCount() > MaximumEntries)
        {
            _feed.RemoveParagraph(0);
        }
    }

    private void AddColoredText(string text, Color color)
    {
        _feed.PushColor(color);
        _feed.AddText(text);
        _feed.Pop();
    }

    private void Reveal()
    {
        _fadeTween?.Kill();
        Modulate = Colors.White;
        if (IsOpen)
        {
            return;
        }

        _fadeTween = CreateTween();
        _fadeTween.TweenInterval(VisibleSeconds);
        _fadeTween.TweenProperty(this, "modulate:a", 0f, FadeSeconds);
    }
}
