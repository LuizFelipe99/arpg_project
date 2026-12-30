using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Interface.Workbench;
using ArpgBase.Items;
using ArpgBase.Mobile;
using ArpgBase.Online;
using ArpgBase.Players;
using ArpgBase.Quests;
using ArpgBase.Rifts;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Interface;

public partial class Hud : CanvasLayer
{
    private const double AnnouncementSeconds = 3.2;
    private const double AnnouncementEntranceSeconds = 0.3;
    private const double AnnouncementExitSeconds = 0.9;
    private const double TransitionSeconds = 0.25;
    private const float DamageFlashOpacity = 0.28f;
    private const int LastLevelWithControls = 10;
    private const float QuestTrackerGap = 10f;

    private static readonly Color RoomMessageColor = new(0.6f, 0.85f, 1f);

    [Export] private PlayerFrame _playerFrame = null!;
    [Export] private Label _zoneLabel = null!;
    [Export] private Label _announcementLabel = null!;
    [Export] private ColorRect _damageFlash = null!;
    [Export] private ColorRect _transitionCover = null!;
    [Export] private ActionBar _actionBar = null!;
    [Export] private InventoryPanel _inventoryPanel = null!;
    [Export] private StashPanel _stashPanel = null!;
    [Export] private MerchantPanel _merchantPanel = null!;
    [Export] private RoomPanel _roomPanel = null!;
    [Export] private GameMenu _gameMenu = null!;
    [Export] private ItemTooltip _itemTooltip = null!;
    [Export] private CharacterWindow _characterWindow = null!;
    [Export] private WorldMapPanel _worldMapPanel = null!;
    [Export] private AugmentPanel _augmentPanel = null!;
    [Export] private SkillTooltip _skillTooltip = null!;
    [Export] private Label _pointsHintLabel = null!;
    [Export] private Label _controlsLabel = null!;
    [Export] private MinimapView _minimap = null!;
    [Export] private MinimapView _areaMap = null!;
    [Export] private BossBar _bossBar = null!;

    private readonly ExclusiveWindowGroup _leftWindows = new();

    private Dictionary<string, Control> _windowsByAction = [];
    private bool _isInTown = true;
    private WorkbenchPanel _workbenchPanel = null!;
    private MarketPanel _marketPanel = null!;
    private HunterPanel _hunterPanel = null!;
    private BestiaryPanel _bestiaryPanel = null!;
    private ContractTrackerView _contractTrackerView = null!;
    private JournalPanel _journalPanel = null!;
    private QuestTrackerView _questTrackerView = null!;
    private ObjectiveMarker _objectiveMarker = null!;
    private StoryCaption _storyCaption = null!;
    private CurrencyApplier _currencyApplier = null!;
    private RiftPanel _riftPanel = null!;
    private RiftTracker _riftTracker = null!;
    private ConfirmationPrompt _riftLeavePrompt = null!;
    private ConfirmationPrompt _quitPrompt = null!;
    private CosmeticPanel _cosmeticPanel = null!;
    private Player _player = null!;
    private Tween? _announcementTween;
    private Tween? _damageFlashTween;

    public event Action<ZoneDefinition>? DestinationSelected;
    public event Action<DifficultyDefinition>? DifficultySelected;
    public event Action<ItemInstance>? ItemForged;
    public event Action? CharacterSwitchRequested;
    public event Action? QuitRequested;
    public event Action<int>? RiftRequested;
    public event Action<string, RiftFightMode>? RiftBossRequested;

    public void Initialize(Player player, EnemyHorde horde, GameCatalog catalog, HudServices services)
    {
        _player = player;
        _playerFrame.Initialize(player, catalog.PlayerFrame);
        _playerFrame.ShowMinions(_skillTooltip);
        _actionBar.Initialize(player, catalog, _skillTooltip);
        _itemTooltip.Initialize(player.Character, catalog);
        _currencyApplier = new CurrencyApplier(
            player.Character, catalog, services.EssenceCrafter, services.Wallet, services.SaveCharacter);
        CreateWorkbenchWindow(player.Character, catalog, services);
        var searchQuery = new ItemSearchQuery();
        _stashPanel.Initialize(
            new StashServices(
                player.Character, catalog, services.Stash, services.CurrencyStash, services.Wallet, searchQuery, services.Actions),
            _itemTooltip);
        _merchantPanel.Initialize(services.Merchant, services.Wallet, catalog, services.Actions, _itemTooltip);
        CreateMarketWindow(player.Character, catalog, services);
        _roomPanel.Initialize(services.Room, catalog, _itemTooltip);
        _roomPanel.VisibilityChanged += ArrangeRoom;
        services.Room.Notified += AnnounceRoomMessage;
        CreateGroupFrames(services.Room, catalog);
        CreateChat(player.Character, catalog, services);
        _inventoryPanel.Initialize(
            player.Character,
            catalog,
            services.Wallet,
            [_workbenchPanel, _stashPanel, _merchantPanel, _marketPanel, _roomPanel],
            searchQuery,
            _itemTooltip,
            _currencyApplier,
            services.Actions);
        _gameMenu.Initialize(catalog);
        _gameMenu.CharacterSwitchRequested += () => CharacterSwitchRequested?.Invoke();
        _gameMenu.QuitRequested += () => QuitRequested?.Invoke();
        _worldMapPanel.Initialize(player.Character, catalog);
        _worldMapPanel.DestinationSelected += SelectDestination;
        _worldMapPanel.DifficultySelected += difficulty => DifficultySelected?.Invoke(difficulty);
        InitializeCharacterWindows(player.Character, catalog);
        _minimap.Initialize(player, horde);
        _areaMap.Initialize(player, horde);
        _bossBar.Initialize(horde);
        CreateRiftWindows(player.Character, catalog, services);
        CreateContractWindows(catalog, services);
        CreateStoryWindows(player.Character, catalog, services);
        _windowsByAction = new Dictionary<string, Control>
        {
            ["toggle_bestiary"] = _bestiaryPanel,
            ["toggle_inventory"] = _inventoryPanel,
            ["toggle_character"] = _characterWindow,
            ["toggle_skills"] = _characterWindow,
            ["toggle_room"] = _roomPanel,
            ["toggle_journal"] = _journalPanel,
            ["toggle_map"] = _worldMapPanel,
            ["toggle_area_map"] = _areaMap
        };
        ArrangeWindows();
        AddWeaponSwap(player.Character);
        AddActiveEffectIcons(player.Character.PotionBelt);
        AddFrameRateCounter();
        _quitPrompt = CreatePrompt(new PromptTexts(
            Localize("Fechar o jogo?"), Localize("Fechar o jogo"), Localize("Continuar jogando")));
        player.Character.Changed += new FrameRefresh(this, RefreshHints).Request;
        RefreshHints();
        player.Damaged += _ => FlashDamage();
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        foreach (var control in GetChildren().OfType<Control>())
        {
            control.Theme ??= _roomPanel.Theme;
        }
    }

    public void AddTouchControls(TouchIntent intent)
    {
        _actionBar.Visible = false;
        _controlsLabel.Visible = false;
        var touchControls = new TouchControls();
        touchControls.Theme = _roomPanel.Theme;
        AddChild(touchControls);
        MoveChild(touchControls, _actionBar.GetIndex() + 1);
        touchControls.Initialize(
            intent, _actionBar, _roomPanel.Theme, _roomPanel.GetThemeStylebox("panel"), IsCoveredByWindow);
    }

    private bool IsCoveredByWindow()
    {
        return _gameMenu.Visible || _quitPrompt.Visible || FindOpenWindows().Any(window => window != _areaMap);
    }

    public void ShowZone(Zone zone, ZoneVisit visit)
    {
        _isInTown = zone.Definition.IsTown;
        _minimap.ShowZone(zone);
        _areaMap.ShowZone(zone);
        _worldMapPanel.ShowZone(zone.Definition);
        _objectiveMarker.ShowZone(zone);
        _questTrackerView.ShowZone(zone.Definition);
        var difficulty = visit.Rift is null ? _player.Character.World.Difficulty : visit.Difficulty;
        _zoneLabel.Text = DescribeZone(zone.Definition, difficulty);
        Announce(zone.Definition.Name, Colors.White);
    }

    public void OpenRiftPanel()
    {
        _riftPanel.Visible = true;
    }

    public void CloseRiftPanel()
    {
        _riftPanel.Visible = false;
    }

    public void TrackRift(RiftRun? run)
    {
        _riftTracker.Track(run);
        _riftLeavePrompt.Visible &= run is not null;
    }

    public void ConfirmRiftLeave(Action leave)
    {
        _riftLeavePrompt.Open(
            Localize("Voltar para a cidade encerra a Fenda.\nO progresso e o tempo desta Fenda se perdem."), leave);
    }

    public void ConfirmQuit(string message, Action quit)
    {
        _quitPrompt.Open(message, quit);
    }

    public void AllowTravel()
    {
        _worldMapPanel.IsTravelAllowed = true;
    }

    public void OpenWorldMap()
    {
        _worldMapPanel.Visible = true;
    }

    public void ForbidTravel()
    {
        _worldMapPanel.IsTravelAllowed = false;
        _worldMapPanel.Visible = false;
    }

    public void OpenForge()
    {
        OpenCounter(_workbenchPanel);
    }

    public void OpenMerchant()
    {
        OpenCounter(_merchantPanel);
    }

    public void OpenMarket()
    {
        OpenCounter(_marketPanel);
    }

    public void OpenHunter()
    {
        OpenCounter(_hunterPanel);
    }

    public void OpenStash()
    {
        OpenCounter(_stashPanel);
    }

    public void CloseCounters()
    {
        _workbenchPanel.Visible = false;
        _stashPanel.Visible = false;
        _merchantPanel.Visible = false;
        _marketPanel.Visible = false;
        _hunterPanel.Visible = false;
    }

    public void PlayTransition(Action changeZone)
    {
        ForbidTravel();
        CloseCounters();
        var transitionTween = CreateTween();
        transitionTween.TweenProperty(_transitionCover, "modulate:a", 1f, TransitionSeconds);
        transitionTween.TweenCallback(Callable.From(changeZone));
        transitionTween.TweenInterval(0.1);
        transitionTween.TweenProperty(_transitionCover, "modulate:a", 0f, TransitionSeconds);
    }

    public void Announce(string message, Color color)
    {
        _announcementLabel.Text = message;
        _announcementLabel.Modulate = new Color(color, 0f);
        _announcementTween?.Kill();
        _announcementTween = CreateTween();
        _announcementTween.TweenProperty(_announcementLabel, "modulate:a", color.A, AnnouncementEntranceSeconds);
        _announcementTween.TweenInterval(AnnouncementSeconds);
        _announcementTween.TweenProperty(_announcementLabel, "modulate:a", 0f, AnnouncementExitSeconds);
    }

    public void OpenJournal(QuestChapter chapter)
    {
        _journalPanel.Open(chapter);
    }

    public void Narrate(StoryLine line)
    {
        _storyCaption.Narrate(line);
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("close_windows"))
        {
            HandleEscape();
            return;
        }

        if (_gameMenu.Visible)
        {
            return;
        }

        foreach (var (toggleAction, window) in _windowsByAction)
        {
            if (inputEvent.IsActionPressed(toggleAction))
            {
                window.Visible = !window.Visible;
                return;
            }
        }
    }

    private void HandleEscape()
    {
        if (_quitPrompt.Visible)
        {
            _quitPrompt.Visible = false;
            return;
        }

        if (_gameMenu.Visible)
        {
            _gameMenu.Visible = false;
            return;
        }

        var openWindows = FindOpenWindows();
        if (openWindows.Count == 0)
        {
            _gameMenu.Visible = true;
            return;
        }

        foreach (var window in openWindows)
        {
            window.Visible = false;
        }
    }

    private List<Control> FindOpenWindows()
    {
        return _windowsByAction.Values
            .Concat([
                _workbenchPanel, _stashPanel, _merchantPanel, _marketPanel, _augmentPanel,
                _riftPanel, _riftLeavePrompt, _hunterPanel, _cosmeticPanel
            ])
            .Where(window => window.Visible)
            .ToList();
    }

    private void CreateGroupFrames(GameRoom room, GameCatalog catalog)
    {
        var groupFrameList = new GroupFrameList();
        AddChild(groupFrameList);
        groupFrameList.Initialize(room, catalog.GroupMemberFrame);
        MoveChild(groupFrameList, _playerFrame.GetIndex() + 1);
    }

    private void CreateChat(Character character, GameCatalog catalog, HudServices services)
    {
        var chatPanel = new ChatPanel { Theme = _roomPanel.Theme };
        AddChild(chatPanel);
        chatPanel.Initialize(
            services.Room, services.GlobalChat, character.Name, catalog, _itemTooltip, () => _gameMenu.Visible);
        _inventoryPanel.ItemLinkRequested += chatPanel.LinkItem;
        MoveChild(chatPanel, _controlsLabel.GetIndex() + 1);
    }

    private void CreateWorkbenchWindow(Character character, GameCatalog catalog, HudServices services)
    {
        _workbenchPanel = CreateStyledPanel<WorkbenchPanel>();
        _workbenchPanel.Initialize(new WorkbenchServices(
            character,
            catalog,
            services.Wallet,
            services.Actions,
            services.ItemForge,
            services.EssenceCrafter,
            _currencyApplier,
            _itemTooltip));
        _workbenchPanel.ItemCrafted += craftedItem => ItemForged?.Invoke(craftedItem);
        _workbenchPanel.VisibilityChanged += () => _itemTooltip.IsComparisonEnabled = !_workbenchPanel.Visible;
        MoveChild(_workbenchPanel, _merchantPanel.GetIndex());
    }

    public void InitializeRiftBossRules(Func<RiftBossDefinition, RiftFightMode, string?> findBossBlockReason)
    {
        _riftPanel.SetBossRules(findBossBlockReason);
    }

    private void CreateMarketWindow(Character character, GameCatalog catalog, HudServices services)
    {
        var marketServices = services.Market is { } market
            ? new MarketServices(character, catalog, services.Wallet, services.Actions, market)
            : null;
        _marketPanel = CreateStyledPanel<MarketPanel>();
        _marketPanel.Initialize(marketServices, _itemTooltip);
        MoveChild(_marketPanel, _merchantPanel.GetIndex() + 1);
    }

    private void CreateRiftWindows(Character character, GameCatalog catalog, HudServices services)
    {
        _riftPanel = CreateStyledPanel<RiftPanel>();
        _riftPanel.Initialize(character, catalog, services.RiftPlanner, () => FindRiftBlockReason(services.Room));
        _riftPanel.RiftRequested += level => RiftRequested?.Invoke(level);
        _riftPanel.BossRequested += (bossId, mode) => RiftBossRequested?.Invoke(bossId, mode);
        _riftLeavePrompt = CreatePrompt(new PromptTexts(
            Localize("Sair da Fenda?"), Localize("Encerrar e voltar"), Localize("Continuar na Fenda")));
        _riftTracker = new RiftTracker
        {
            AnchorLeft = 1f,
            AnchorRight = 1f,
            OffsetLeft = -254f,
            OffsetTop = _zoneLabel.OffsetBottom + 8f,
            OffsetRight = _zoneLabel.OffsetRight
        };
        _riftTracker.Initialize(Color.FromHtml(catalog.Rifts.ColorHex));
        AddChild(_riftTracker);
        MoveChild(_riftTracker, _zoneLabel.GetIndex() + 1);
    }

    private ConfirmationPrompt CreatePrompt(PromptTexts texts)
    {
        var prompt = new ConfirmationPrompt();
        AddChild(prompt);
        prompt.Initialize(texts, _roomPanel.Theme, _roomPanel.GetThemeStylebox("panel"));
        return prompt;
    }

    private void CreateContractWindows(GameCatalog catalog, HudServices services)
    {
        _hunterPanel = CreateStyledPanel<HunterPanel>();
        _hunterPanel.Initialize(services.Contracts, services.HunterShop, services.Wallet, catalog, services.Actions);
        _contractTrackerView = new ContractTrackerView
        {
            AnchorLeft = 1f,
            AnchorRight = 1f,
            OffsetLeft = -254f,
            OffsetTop = _zoneLabel.OffsetBottom + 8f,
            OffsetRight = _zoneLabel.OffsetRight
        };
        _contractTrackerView.Initialize(services.Contracts);
        AddChild(_contractTrackerView);
        MoveChild(_contractTrackerView, _zoneLabel.GetIndex() + 1);
        _riftTracker.VisibilityChanged += () => _contractTrackerView.Visible = !_riftTracker.Visible;
        _contractTrackerView.Visible = !_riftTracker.Visible;
        _bestiaryPanel = CreateStyledPanel<BestiaryPanel>();
        _bestiaryPanel.Initialize(_player.Character, catalog);
    }

    private void CreateStoryWindows(Character character, GameCatalog catalog, HudServices services)
    {
        _storyCaption = new StoryCaption();
        AddChild(_storyCaption);
        MoveChild(_storyCaption, _announcementLabel.GetIndex() + 1);
        _journalPanel = CreateStyledPanel<JournalPanel>();
        _journalPanel.Initialize(character, catalog, services.Actions);
        _questTrackerView = new QuestTrackerView
        {
            AnchorLeft = 1f,
            AnchorRight = 1f,
            GrowHorizontal = Control.GrowDirection.Begin,
            OffsetLeft = _contractTrackerView.OffsetRight - 1f,
            OffsetTop = _zoneLabel.OffsetBottom + 8f,
            OffsetRight = _contractTrackerView.OffsetRight
        };
        _questTrackerView.Initialize(character, catalog);
        AddChild(_questTrackerView);
        MoveChild(_questTrackerView, _contractTrackerView.GetIndex() + 1);
        _questTrackerView.Resized += PlaceContractTracker;
        _contractTrackerView.VisibilityChanged += () => _questTrackerView.Visible = _contractTrackerView.Visible;
        _questTrackerView.Visible = _contractTrackerView.Visible;
        PlaceContractTracker();
        _areaMap.VisibilityChanged += ShowTrackerDetails;
        _objectiveMarker = new ObjectiveMarker(_questTrackerView);
        _minimap.Objective = _objectiveMarker;
        _areaMap.Objective = _objectiveMarker;
        _worldMapPanel.Objective = _objectiveMarker;
    }

    private void ShowTrackerDetails()
    {
        _questTrackerView.ShowDetails(_areaMap.Visible);
        _contractTrackerView.ShowDetails(_areaMap.Visible);
    }

    private void PlaceContractTracker()
    {
        var top = _questTrackerView.Position.Y + _questTrackerView.Size.Y + QuestTrackerGap;
        _contractTrackerView.OffsetTop = top;
        _contractTrackerView.OffsetBottom = top;
    }

    private static string? FindRiftBlockReason(GameRoom room)
    {
        return room.IsGuest
            ? Localize($"Na sala, {room.Expedition.LeaderName} abre a Fenda. Aperte P e use Ir até o grupo.")
            : null;
    }

    private TPanel CreateStyledPanel<TPanel>() where TPanel : PanelContainer, new()
    {
        var panel = new TPanel { Visible = false, Theme = _roomPanel.Theme };
        panel.AddThemeStyleboxOverride("panel", _roomPanel.GetThemeStylebox("panel"));
        AddChild(panel);
        return panel;
    }

    private void InitializeCharacterWindows(Character character, GameCatalog catalog)
    {
        _characterWindow.Initialize(character, catalog, _skillTooltip, () => _isInTown);
        _characterWindow.CharacterSwitchRequested += () => CharacterSwitchRequested?.Invoke();
        _cosmeticPanel = CreateStyledPanel<CosmeticPanel>();
        _cosmeticPanel.Initialize(character, catalog);
        _characterWindow.CosmeticsRequested += () =>
        {
            _characterWindow.Visible = false;
            _cosmeticPanel.Visible = true;
        };
        _augmentPanel.Initialize(character, catalog, _skillTooltip);
        _characterWindow.AugmentsRequested += skill =>
        {
            _characterWindow.Visible = false;
            _augmentPanel.Open(skill);
        };
        _characterWindow.VisibilityChanged += () => _augmentPanel.Visible &= !_characterWindow.Visible;
        _augmentPanel.BackRequested += () => _characterWindow.Visible = true;
    }

    private void AddWeaponSwap(Character character)
    {
        var weaponSwapInput = new WeaponSwapInput();
        weaponSwapInput.Initialize(character, () => _gameMenu.Visible);
        AddChild(weaponSwapInput);
    }

    private void AddFrameRateCounter()
    {
        AddChild(new FrameRateCounter
        {
            AnchorLeft = 1f,
            AnchorTop = 1f,
            AnchorRight = 1f,
            AnchorBottom = 1f,
            OffsetLeft = -220f,
            OffsetTop = -30f,
            OffsetRight = -12f,
            OffsetBottom = -8f
        });
    }

    private void AddActiveEffectIcons(PotionBelt belt)
    {
        var activeEffectIconBar = new ActiveEffectIconBar();
        activeEffectIconBar.Initialize(belt, _skillTooltip);
        _playerFrame.AttachBelow(activeEffectIconBar);
    }

    private void ArrangeWindows()
    {
        Control[] leftWindows =
        [
            _characterWindow, _augmentPanel, _worldMapPanel, _stashPanel,
            _merchantPanel, _marketPanel, _workbenchPanel, _roomPanel, _riftPanel, _hunterPanel, _journalPanel
        ];
        var windowLayout = new WindowLayout(
            GetViewport(), new WindowSpace(GetViewport(), _inventoryPanel, _playerFrame, _actionBar), _inventoryPanel);
        foreach (var window in leftWindows.Append(_cosmeticPanel))
        {
            _leftWindows.Add(window);
            windowLayout.Add(window, ChooseAlignment(window));
        }

        _leftWindows.Add(_bestiaryPanel);
        windowLayout.Add(_bestiaryPanel, WindowAlignment.Left);
        foreach (var wideWindow in new Control[] { _worldMapPanel, _augmentPanel })
        {
            KeepApartFromInventory(wideWindow);
        }
    }

    private WindowAlignment ChooseAlignment(Control window)
    {
        if (window == _marketPanel)
        {
            return WindowAlignment.Fill;
        }

        if (window == _characterWindow || window == _worldMapPanel)
        {
            return WindowAlignment.Wide;
        }

        Control[] centeredWindows = [_augmentPanel, _cosmeticPanel];
        return centeredWindows.Contains(window) ? WindowAlignment.Center : WindowAlignment.Left;
    }

    private void KeepApartFromInventory(Control wideWindow)
    {
        wideWindow.VisibilityChanged += () => _inventoryPanel.Visible &= !wideWindow.Visible;
        _inventoryPanel.VisibilityChanged += () => wideWindow.Visible &= !_inventoryPanel.Visible;
    }

    private void OpenCounter(Control counter)
    {
        counter.Visible = true;
        _inventoryPanel.Visible = true;
    }

    private void ArrangeRoom()
    {
        if (!_roomPanel.Visible)
        {
            return;
        }

        _inventoryPanel.Visible = true;
    }

    private void AnnounceRoomMessage(string message)
    {
        if (_roomPanel.Visible)
        {
            return;
        }

        Announce(message, RoomMessageColor);
    }

    private void RefreshHints()
    {
        _controlsLabel.Visible = !MobilePlatform.IsActive && _player.Character.Level <= LastLevelWithControls;
        _pointsHintLabel.Text = MobilePlatform.HideKeys(DescribeAvailablePoints(_player.Character));
    }

    private static string DescribeAvailablePoints(Character character)
    {
        var hints = new List<string>();
        if (character.AvailableAttributePoints > 0)
        {
            hints.Add(Localize($"{character.AvailableAttributePoints} atributo [C]"));
        }

        if (character.Skills.CanInvestSkillPoint())
        {
            hints.Add(Localize($"{character.Skills.AvailableSkillPoints} magia [K]"));
        }

        if (character.Skills.CanInvestAugmentPoint())
        {
            hints.Add(Localize($"{character.Skills.AvailableAugmentPoints} aprimoramento [K]"));
        }

        if (character.IsAtMaximumLevel && character.Paragon.HasInvestableNode())
        {
            hints.Add(Localize($"{character.Paragon.AvailablePoints} paragon [C]"));
        }

        return hints.Count == 0 ? string.Empty : Localize($"Pontos livres:  {string.Join("  •  ", hints)}");
    }

    private static string DescribeZone(ZoneDefinition zone, DifficultyDefinition difficulty)
    {
        if (RiftZones.IsBossArena(zone))
        {
            return Localize($"{zone.Name}\n{difficulty.Name}  •  Chefe da Fenda nível {difficulty.GetLevel(zone)}");
        }

        if (RiftZones.IsRift(zone))
        {
            return RiftZones.IsArena(zone)
                ? Localize($"{zone.Name}\n{difficulty.Name}  •  Guardião nível {difficulty.GetLevel(zone)}")
                : Localize($"{zone.Name}\n{difficulty.Name}  •  Inimigos nível {difficulty.GetLevel(zone)}");
        }

        return zone.Kind switch
        {
            ZoneKind.Town => Localize($"Ato {zone.Act}  •  {zone.Name}\n{difficulty.Name}  •  Área segura"),
            ZoneKind.Boss => Localize($"Ato {zone.Act}  •  {zone.Name}\n{difficulty.Name}  •  Chefe nível {difficulty.GetLevel(zone)}"),
            _ => Localize($"Ato {zone.Act}  •  {zone.Name}\n{difficulty.Name}  •  Inimigos nível {difficulty.GetLevel(zone)}")
        };
    }

    private void SelectDestination(ZoneDefinition zone)
    {
        DestinationSelected?.Invoke(zone);
    }

    private void FlashDamage()
    {
        if (GameSettings.ReducesFlashes)
        {
            return;
        }

        _damageFlash.Modulate = new Color(1f, 1f, 1f, DamageFlashOpacity);
        _damageFlashTween?.Kill();
        _damageFlashTween = CreateTween();
        _damageFlashTween.TweenProperty(_damageFlash, "modulate:a", 0f, 0.25);
    }
}
