using ArpgBase.Accounts;
using ArpgBase.Chat;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Online;
using Godot;

namespace ArpgBase.Interface;

public partial class ChatPanel : PanelContainer
{
    private const string OpenAction = "open_chat";
    private const double VisibleSeconds = 10d;
    private const double FadeSeconds = 0.8d;
    private const int FontSize = 13;

    private const string UnreadMark = " •";

    private static readonly ChatScope?[] TabScopes = [ChatScope.Local, ChatScope.Global, null];
    private static readonly Color BackgroundColor = new(0.04f, 0.03f, 0.07f, 0.82f);

    private readonly StyleBoxFlat _background = new()
    {
        ContentMarginLeft = PanelReshaper.EdgeWidth,
        ContentMarginTop = PanelReshaper.EdgeWidth,
        ContentMarginRight = PanelReshaper.EdgeWidth,
        ContentMarginBottom = PanelReshaper.EdgeWidth
    };

    private readonly HBoxContainer _header = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly PanelTabs _tabs = new();
    private readonly Label _dragHandle = new()
    {
        HorizontalAlignment = HorizontalAlignment.Right,
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
        MouseFilter = MouseFilterEnum.Stop,
        MouseDefaultCursorShape = CursorShape.Move
    };

    private readonly ChatFeed _feed = new();
    private readonly HBoxContainer _inputRow = new() { Visible = false };
    private readonly Label _scopeLabel = new();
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
    private int _tabIndex;
    private bool _hasChosenTab;
    private ChatScope _writingScope;
    private GameCatalog _catalog = null!;
    private ItemTooltip _tooltip = null!;
    private TradeOfferSerializer _itemSerializer = null!;
    private ItemInstance? _linkedItem;
    private PanelGrip _heldGrip;
    private Vector2 _grabPoint;
    private Rect2 _grabbedPanel;
    private int _restingIndex;

    private bool IsOpen => _inputRow.Visible;
    private ChatScope? VisibleScope => TabScopes[_tabIndex];
    private string LinkedLabel => _linkedItem is { } item ? CreateLabel(item) : string.Empty;

    public void Initialize(
        GameRoom room,
        GlobalChat? global,
        string characterName,
        GameCatalog catalog,
        ItemTooltip tooltip,
        Func<bool> isBlocked)
    {
        _room = room;
        _global = global;
        _characterName = characterName;
        _catalog = catalog;
        _tooltip = tooltip;
        _itemSerializer = new TradeOfferSerializer(catalog);
        _isBlocked = isBlocked;
        BuildContent();
        Place();
        GetViewport().SizeChanged += Place;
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
        GetViewport().SizeChanged -= Place;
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

        if (TryReshape(inputEvent))
        {
            GetViewport().SetInputAsHandled();
            return;
        }

        if (inputEvent is InputEventMouseButton { Pressed: true, ShiftPressed: false }
            && !GetGlobalRect().HasPoint(GetGlobalMousePosition()))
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
            ChooseTab((_tabIndex + 1) % TabScopes.Length);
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
        Modulate = Colors.Transparent;
        AddThemeStyleboxOverride("panel", _background);
        _feed.Initialize(_catalog, FontSize);
        _feed.ItemHovered += item => _tooltip.TrackLink(item, this);
        _input.AddThemeFontSizeOverride("font_size", FontSize);
        _scopeLabel.AddThemeFontSizeOverride("font_size", FontSize);
        _dragHandle.Text = Localize("Chat");
        _dragHandle.TooltipText = Localize(
            "Arraste para mover. Puxe as bordas para mudar o tamanho. Dois cliques voltam ao padrão.");
        _dragHandle.AddThemeFontSizeOverride("font_size", FontSize);
        _dragHandle.AddThemeColorOverride("font_color", ChatFeed.GetColor(ChatScope.Notice));
        _tabs.Initialize(TabScopes.Select(DescribeTab).ToList(), _tabIndex, FontSize);
        _tabs.TabSelected += ChooseTab;
        _tabs.TooltipText = Localize("Tab: trocar de aba");
        _header.AddChild(_tabs);
        _header.AddChild(_dragHandle);
        _input.TextSubmitted += Submit;
        _inputRow.AddChild(_scopeLabel);
        _inputRow.AddChild(_input);
        var content = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        content.AddChild(_header);
        content.AddChild(_feed);
        content.AddChild(_inputRow);
        AddChild(content);
        ApplyOpenState(false);
        RefreshScope();
    }

    private void Place()
    {
        var area = GetViewportRect().Size;
        Occupy(GameSettings.ChatPlacement?.Place(area) ?? ChatPlacement.PlaceDefault(area));
    }

    private void Occupy(Rect2 panel)
    {
        Position = panel.Position;
        Size = panel.Size;
    }

    private bool TryReshape(InputEvent inputEvent)
    {
        return inputEvent switch
        {
            InputEventMouseMotion => TryDrag(),
            InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press => TryGrab(press.DoubleClick),
            InputEventMouseButton { ButtonIndex: MouseButton.Left } => TryRelease(),
            _ => false
        };
    }

    private bool TryGrab(bool isDoubleClick)
    {
        var grip = FindGripUnderPointer();
        if (grip == PanelGrip.None)
        {
            return false;
        }

        if (grip == PanelGrip.Move && isDoubleClick)
        {
            GameSettings.ChangeChatPlacement(null);
            Place();
            return true;
        }

        _heldGrip = grip;
        _grabPoint = GetGlobalMousePosition();
        _grabbedPanel = GetRect();
        return true;
    }

    private bool TryDrag()
    {
        if (_heldGrip == PanelGrip.None)
        {
            MouseDefaultCursorShape = ChooseCursor(FindGripUnderPointer());
            return false;
        }

        Occupy(PanelReshaper.Reshape(
            _grabbedPanel,
            GetGlobalMousePosition() - _grabPoint,
            _heldGrip,
            ChatPlacement.MinimumSize,
            GetViewportRect().Size));
        return true;
    }

    private bool TryRelease()
    {
        if (_heldGrip == PanelGrip.None)
        {
            return false;
        }

        _heldGrip = PanelGrip.None;
        GameSettings.ChangeChatPlacement(ChatPlacement.Create(GetRect(), GetViewportRect().Size));
        return true;
    }

    private PanelGrip FindGripUnderPointer()
    {
        var pointer = GetGlobalMousePosition();
        return _tabs.GetGlobalRect().HasPoint(pointer)
            ? PanelGrip.None
            : PanelReshaper.FindGrip(GetRect(), pointer, _header.Size.Y);
    }

    private static CursorShape ChooseCursor(PanelGrip grip)
    {
        return grip switch
        {
            PanelGrip.Left or PanelGrip.Right => CursorShape.Hsize,
            PanelGrip.Top or PanelGrip.Bottom => CursorShape.Vsize,
            PanelGrip.Left | PanelGrip.Top or PanelGrip.Right | PanelGrip.Bottom => CursorShape.Fdiagsize,
            PanelGrip.Right | PanelGrip.Top or PanelGrip.Left | PanelGrip.Bottom => CursorShape.Bdiagsize,
            _ => CursorShape.Arrow
        };
    }

    private void Open()
    {
        if (_global is null && !_room.IsOpen)
        {
            ShowNotice(Localize("Para conversar, entre em uma sala (P) ou jogue no modo online."));
            return;
        }

        _restingIndex = GetIndex();
        MoveToFront();
        ChooseStartingTab();
        ApplyOpenState(true);
        ShowTab(_tabIndex);
        RefreshScope();
        Reveal();
        _input.GrabFocus();
        _input.Edit();
    }

    private void Close()
    {
        _linkedItem = null;
        _input.Clear();
        _input.ReleaseFocus();
        _feed.ShowOnly(null);
        ClearUnreadMarks(includesEveryTab: true);
        _tooltip.TrackLink(null, this);
        GetParent().MoveChild(this, _restingIndex);
        ApplyOpenState(false);
        Reveal();
    }

    private void ApplyOpenState(bool isOpen)
    {
        _heldGrip = PanelGrip.None;
        _header.Visible = isOpen;
        _inputRow.Visible = isOpen;
        _background.BgColor = isOpen ? BackgroundColor : Colors.Transparent;
        MouseFilter = isOpen ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
        _feed.MouseFilter = MouseFilter;
        _feed.ScrollActive = isOpen;
        _feed.ScrollToLine(Math.Max(0, _feed.GetLineCount() - 1));
    }

    public void LinkItem(ItemInstance item)
    {
        if (!IsOpen)
        {
            Open();
        }

        if (!IsOpen)
        {
            return;
        }

        var draft = _input.Text;
        if (_linkedItem is not null)
        {
            draft = draft.Replace(LinkedLabel, string.Empty).TrimEnd();
        }

        var separator = draft.Length == 0 || draft.EndsWith(' ') ? string.Empty : " ";
        var linkedDraft = $"{draft}{separator}{CreateLabel(item)} ";
        if (linkedDraft.Length > ChatText.MaximumLength)
        {
            ShowNotice(Localize("A mensagem ficou grande demais para o item."));
            return;
        }

        _linkedItem = item;
        _input.Text = linkedDraft;
        _input.CaretColumn = linkedDraft.Length;
    }

    private void ChooseStartingTab()
    {
        if (_hasChosenTab)
        {
            return;
        }

        var startingScope = _room.IsOpen || _global is null ? ChatScope.Local : ChatScope.Global;
        _writingScope = startingScope;
        _tabIndex = Array.IndexOf(TabScopes, startingScope);
    }

    private void ChooseTab(int tabIndex)
    {
        _hasChosenTab = true;
        ShowTab(tabIndex);
    }

    private void ShowTab(int tabIndex)
    {
        _tabIndex = tabIndex;
        _writingScope = VisibleScope ?? _writingScope;
        _tabs.Select(tabIndex);
        _feed.ShowOnly(VisibleScope);
        ClearUnreadMarks(includesEveryTab: VisibleScope is null);
        RefreshScope();
    }

    private void ClearUnreadMarks(bool includesEveryTab)
    {
        for (var tabIndex = 0; tabIndex < TabScopes.Length; tabIndex++)
        {
            if (includesEveryTab || tabIndex == _tabIndex)
            {
                _tabs.Rename(tabIndex, DescribeTab(TabScopes[tabIndex]));
            }
        }
    }

    private static string DescribeTab(ChatScope? scope) =>
        scope is { } knownScope ? ChatFeed.GetName(knownScope) : Localize("Tudo");

    private string CreateLabel(ItemInstance item) =>
        ChatItemMark.CreateLabel(_catalog.GetItem(item.DefinitionId).Name);

    private bool IsAvailable(ChatScope scope) => scope == ChatScope.Local ? _room.IsOpen : _global is not null;

    private static string DescribeUnavailability(ChatScope scope)
    {
        return scope == ChatScope.Local
            ? Localize("Entre em uma sala (P) para falar no Local")
            : Localize("O Global só funciona no modo online");
    }

    private void RefreshScope()
    {
        if (IsOpen && _global is null && !_room.IsOpen)
        {
            Close();
            return;
        }

        _scopeLabel.Text = $"{ChatFeed.GetName(_writingScope)}:";
        _scopeLabel.AddThemeColorOverride("font_color", ChatFeed.GetColor(_writingScope));
        _input.PlaceholderText = DescribeInput();
    }

    private string DescribeInput()
    {
        if (!IsAvailable(_writingScope))
        {
            return DescribeUnavailability(_writingScope);
        }

        return _writingScope == ChatScope.Global
            ? Localize("Falar com todos que estão online")
            : Localize("Falar com a sala");
    }

    private void Submit(string draft)
    {
        var item = _linkedItem;
        var markedDraft = item is null ? null : ChatItemMark.Attach(draft, LinkedLabel);
        var sentItem = markedDraft is null ? null : item;
        var text = ChatItemMark.Clean(markedDraft ?? draft, sentItem is not null);
        Close();
        if (text is null)
        {
            return;
        }

        if (!IsAvailable(_writingScope))
        {
            ShowNotice(DescribeUnavailability(_writingScope));
            return;
        }

        if (_writingScope == ChatScope.Global)
        {
            _ = SendToEveryoneAsync(text, sentItem);
            return;
        }

        SendToRoom(text, sentItem);
    }

    private void SendToRoom(string text, ItemInstance? item)
    {
        if (!_roomPace.TrySend(DateTimeOffset.UtcNow))
        {
            ShowNotice(Localize("Espere um pouco antes de mandar outra mensagem."));
            return;
        }

        _room.Chat.Send(_characterName, text, item is null ? string.Empty : _itemSerializer.Serialize([item]));
    }

    private async Task SendToEveryoneAsync(string text, ItemInstance? item)
    {
        var result = await _global!.SendAsync(text, item?.Id);
        if (_listening.IsCancellationRequested)
        {
            return;
        }

        if (result.Failure is { } failure)
        {
            ShowNotice(failure.Message);
            return;
        }

        if (item is not null && result.Content?.Item is null)
        {
            ShowNotice(Localize("O servidor precisa ser atualizado para mostrar itens no chat."));
        }
    }

    private void ShowRoomMessage(RoomMessage message)
    {
        var item = message.SerializedItem.Length == 0
            ? null
            : _itemSerializer.Deserialize(message.SerializedItem).FirstOrDefault();
        Show(new ChatEntry(ChatScope.Local, message.Sender, message.Text, item));
        Reveal();
    }

    private void ShowGlobalMessage(ChatMessageDocument message, bool isHistory)
    {
        var item = message.Item is { } content ? OnlineItems.Read(content, _catalog) : null;
        Show(message.IsDrop && item is not null
            ? new ChatEntry(ChatScope.Global, string.Empty, DescribeDrop(message.Sender, item), item)
            : new ChatEntry(ChatScope.Global, message.Sender, message.Text, item));
        if (!isHistory)
        {
            Reveal();
        }
    }

    private string DescribeDrop(string finder, ItemInstance item)
    {
        if (_catalog.GetItem(item.DefinitionId).Unique is not { } unique)
        {
            return Localize($"{finder} encontrou {ChatItemMark.Mark}!");
        }

        var bossName = _catalog.GetEnemy(unique.BossEnemyId).Name;
        return Localize($"{finder} encontrou {ChatItemMark.Mark}, de {bossName}!");
    }

    private void ShowNotice(string text)
    {
        Show(new ChatEntry(ChatScope.Notice, string.Empty, text));
        Reveal();
    }

    private void Show(ChatEntry entry)
    {
        _feed.Add(entry);
        if (!IsOpen || entry.IsVisibleIn(VisibleScope))
        {
            return;
        }

        _tabs.Rename(Array.IndexOf(TabScopes, entry.Scope), ChatFeed.GetName(entry.Scope) + UnreadMark);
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
