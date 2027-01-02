using ArpgBase.Mobile;
using System.Globalization;
using ArpgBase.Accounts;
using ArpgBase.Actions;
using ArpgBase.Audio;
using ArpgBase.Combat;
using ArpgBase.Contracts;
using ArpgBase.Enemies;
using ArpgBase.Interface;
using ArpgBase.Items;
using ArpgBase.Online;
using ArpgBase.Persistence;
using ArpgBase.Players;
using ArpgBase.Quests;
using ArpgBase.Rifts;
using ArpgBase.Visuals;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Core;

public partial class Game : Node2D, ILiveAccount, ILoadingScene
{
    private const double RespawnDelaySeconds = 1.6d;
    private const int FramesPerStage = 2;

    private static readonly Vector2 ReturnPortalOffset = new(0f, 190f);
    private static readonly Vector2 TownPortalOffset = new(0f, -30f);
    private static readonly Color DangerColor = new(1f, 0.35f, 0.35f);
    private static readonly Color RewardColor = new(0.55f, 0.9f, 1f);
    private static readonly Color ParagonColor = new(0.84f, 0.76f, 1f);
    private static readonly Color BossColor = new(1f, 0.62f, 0.25f);

    private readonly Random _random = new();
    private readonly TouchIntent _touchIntent = new();
    private readonly TaskCompletionSource _loading = new();

    [Export] private ZoneNavigator _navigator = null!;
    [Export] private LootSpawner _lootSpawner = null!;
    [Export] private EnemyHorde _horde = null!;
    [Export] private Player _player = null!;
    [Export] private CombatDirector _combatDirector = null!;
    [Export] private CombatEffects _effects = null!;
    [Export] private HazardField _hazards = null!;
    [Export] private CharacterAutosave _autosave = null!;
    [Export] private GameRoom _room = null!;
    [Export] private Hud _hud = null!;

    private GameCatalog _catalog = null!;
    private AccountWallet _wallet = null!;
    private AccountStash _stash = null!;
    private IActionRunner _actions = null!;
    private ContractTracker _contracts = null!;
    private Merchant _merchant = null!;
    private bool _hasLeftTown = true;
    private GroupTravel _groupTravel = null!;
    private BossChargeTracker _bossChargeTracker = null!;
    private LootCompanion _companion = null!;
    private MapMechanicDirector _mapMechanics = null!;
    private TestGrounds _testGrounds = null!;
    private RiftPlanner _riftPlanner = null!;
    private RiftDirector _rifts = null!;
    private RiftBossDirector _riftBosses = null!;
    private StoryTeller _story = null!;
    private SoundBoard _soundBoard = null!;
    private LootGenerator _lootGenerator = null!;
    private bool _isLoaded;

    public event Action<string, float>? LoadingAdvanced;

    public Task Loading => _loading.Task;

    public override void _Ready()
    {
        GameSettings.Apply();
        LoadInStages();
    }

    private async void LoadInStages()
    {
        ProcessMode = ProcessModeEnum.Disabled;
        Visible = false;
        _hud.Visible = false;
        (string Status, Action Prepare)[] stages =
        [
            (Localize("Abrindo o portal..."), PrepareCatalog),
            (Localize("Chamando o herói..."), PrepareHero),
            (Localize("Separando os itens..."), PrepareInterface),
            (Localize("Traçando os caminhos..."), PrepareJourney),
            (Localize("Desenhando o mapa..."), EnterWorld)
        ];
        for (var stageIndex = 0; stageIndex < stages.Length; stageIndex++)
        {
            LoadingAdvanced?.Invoke(stages[stageIndex].Status, (stageIndex + 1f) / (stages.Length + 1f));
            if (!await TryShowProgressAsync())
            {
                return;
            }

            stages[stageIndex].Prepare();
        }

        _isLoaded = true;
        _loading.TrySetResult();
    }

    private async Task<bool> TryShowProgressAsync()
    {
        for (var frame = 0; frame < FramesPerStage && IsInsideTree(); frame++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        return IsInsideTree();
    }

    private void PrepareCatalog()
    {
        _catalog = new GameCatalog();
        _riftPlanner = new RiftPlanner(_catalog);
        _soundBoard = CreateSoundBoard();
    }

    private void PrepareHero()
    {
        _combatDirector.Initialize(_catalog, _random, _soundBoard);
        InitializePlayer();
        _lootGenerator = new LootGenerator(_catalog, _random);
        _wallet = new AccountWallet(GameSession.Saves);
        _autosave.Saving += _wallet.SavePendingChanges;
        InitializeActions(_lootGenerator);
        _lootSpawner.Initialize(_catalog, _actions, _wallet, _random, _player);
        _lootSpawner.ItemCollected += _autosave.SaveSoon;
        _mapMechanics = new MapMechanicDirector(
            _catalog, _horde, _hazards, _lootSpawner, _random, mechanicId => _player.Character.Paragon.FindBoost(mechanicId));
        _testGrounds = new TestGrounds(_catalog);
        _companion = new LootCompanion();
        _companion.Initialize(_catalog.Companion, _player, _lootSpawner);
        AddChild(_companion);
        _player.Character.ItemDropped += DropNearPlayer;
        _player.Character.DropRequested += DropFromInventory;
    }

    private void PrepareInterface()
    {
        _contracts = new ContractTracker(
            _catalog, _player.Character, contract => _actions.RunAsync(new CompleteContract(contract.Id)));
        _contracts.RefreshWeek();
        _hud.Initialize(_player, _horde, _catalog, CreateHudServices(_lootGenerator));
        if (MobilePlatform.IsActive)
        {
            _hud.AddTouchControls(_touchIntent);
        }

        _story = new StoryTeller(_catalog.Quests, _player.Character, _hud.Narrate);
        _player.Character.Quests.QuestCompleted += AnnounceQuest;
        _hud.ItemForged += CelebrateForge;
        _hud.DestinationSelected += zone => TravelOnOwn(zone, true);
        _hud.CharacterSwitchRequested += () =>
            GameSession.OpenScene(GetTree(), GameSession.CharacterSelectionScenePath);
        _hud.QuitRequested += () => GameSession.Quit(GetTree());
        _hud.DifficultySelected += ChangeDifficulty;
    }

    private void PrepareJourney()
    {
        _horde.EnemyDied += HandleEnemyDeath;
        _bossChargeTracker = new BossChargeTracker(_player.Character.PotionBelt);
        _horde.BossAnnounced += message => _hud.Announce(message, BossColor);
        _navigator.Initialize(_catalog, _player, _random);
        _groupTravel = new GroupTravel(
            _catalog,
            _riftPlanner,
            _navigator,
            _room,
            _player,
            Travel,
            message => _hud.Announce(message, RewardColor));
        _groupTravel.Initialize();
        ConnectVisuals();
        ConnectWeather();
        _navigator.ZoneBuilt += ConnectZone;
        _navigator.ZoneEntered += HandleZoneEntered;
        new AudioCues(_soundBoard, CreateMusicPlayer()).Connect(_player, _lootSpawner, _navigator);
        InitializeRifts();
        ConnectContracts();
    }

    private void EnterWorld()
    {
        Visible = true;
        _hud.Visible = true;
        ProcessMode = ProcessModeEnum.Inherit;
        _navigator.Enter(_catalog.GetTownOrDefault(_player.Character.World.HomeTownId), false);
    }

    public override void _EnterTree()
    {
        GetTree().AutoAcceptQuit = false;
        GetTree().QuitOnGoBack = false;
    }

    public override void _ExitTree()
    {
        _loading.TrySetResult();
        GameSession.Link?.Detach(this);
        GetTree().AutoAcceptQuit = !GameSession.IsOnline;
        GetTree().QuitOnGoBack = true;
    }

    public override void _Notification(int what)
    {
        if (!_isLoaded)
        {
            QuitWhileLoading(what);
            return;
        }

        switch ((long)what)
        {
            case NotificationWMCloseRequest:
                ConfirmWindowClose();
                return;
            case NotificationWMGoBackRequest:
                MobilePlatform.Press("close_windows");
                return;
            case NotificationApplicationPaused:
                _autosave.SaveEverything();
                return;
        }
    }

    private void QuitWhileLoading(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            GameSession.Quit(GetTree());
        }
    }

    Guid ILiveAccount.CharacterId => Guid.Parse(GameSession.SlotName);

    void ILiveAccount.SaveEverything() => _autosave.SaveEverything();

    void ILiveAccount.Apply(AccountChange change)
    {
        change.ApplyTo(_player.Character, _wallet, _stash);
        _autosave.SavePendingChanges();
    }

    private void ConfirmWindowClose()
    {
        if (GameSession.Link?.WouldLoseChanges == true)
        {
            GameSession.Quit(GetTree());
            return;
        }

        _hud.ConfirmQuit(DescribeQuit(), () => GameSession.Quit(GetTree()));
    }

    private string DescribeQuit()
    {
        var consequences = new List<string> { Localize("Seu progresso é salvo ao fechar.") };
        if (IsInsideRift(_navigator.CurrentZone.Definition) || IsInsideRift(_navigator.SuspendedDefinition))
        {
            consequences.Add(Localize("O progresso e o tempo desta Fenda se perdem."));
        }

        if (_room.IsHost)
        {
            consequences.Add(Localize("A sala fecha para os seus amigos."));
        }

        return string.Join('\n', consequences);
    }

    private static bool IsInsideRift(ZoneDefinition? zone) => zone is not null && RiftZones.IsRift(zone);

    private void InitializeActions(LootGenerator lootGenerator)
    {
        var character = _player.Character;
        _stash = new AccountStash(GameSession.Saves, _catalog, _autosave.SavePendingChanges);
        _stash.Reload();
        _merchant = new Merchant(_catalog, lootGenerator, _wallet, character, _autosave.SavePendingChanges, _random);
        if (GameSession.Link is { } link)
        {
            link.Attach(this);
            _actions = new OnlineActionRunner(link, Guid.Parse(GameSession.SlotName), character, _merchant);
            return;
        }

        _actions = new LocalActionRunner(new ActionExecutor(
            _catalog, _random, character, _wallet, _stash, _merchant, _autosave.SavePendingChanges));
    }

    private void InitializeRifts()
    {
        _rifts = new RiftDirector(
            _catalog,
            _riftPlanner,
            _navigator,
            _horde,
            _player,
            _lootSpawner,
            _mapMechanics,
            _room,
            _groupTravel,
            _hud,
            Travel,
            _random);
        _rifts.Initialize();
        _hud.RiftRequested += _rifts.Begin;
        _riftBosses = new RiftBossDirector(
            _catalog,
            _riftPlanner,
            _navigator,
            _player,
            _lootSpawner,
            _groupTravel,
            _hud,
            Travel,
            _random);
        _riftBosses.Initialize();
        _hud.RiftBossRequested += _riftBosses.Begin;
        _hud.InitializeRiftBossRules(_riftBosses.FindBlockReason);
    }

    private void ConnectContracts()
    {
        _contracts.ContractCompleted += AnnounceContract;
        _rifts.RiftCompleted += _contracts.RecordRiftCompleted;
        _riftBosses.BossDefeated += (boss, fightSeconds) => _contracts.RecordRiftBoss(boss.Id, fightSeconds);
        _mapMechanics.MechanicCompleted += RecordMechanic;
        _room.Mechanics.MirroredMechanicCompleted += RecordMechanic;
    }

    private void AnnounceContract(WeeklyContract contract)
    {
        _hud.Announce(Localize($"Contrato cumprido!\n{contract.Description}\n+{contract.Marks} Marcas do Caçador"), RewardColor);
        _autosave.SavePendingChanges();
    }

    private void AnnounceQuest(QuestDefinition quest)
    {
        _hud.Narrate(new StoryLine(
            StoryTone.Quest, Localize($"{quest.Title}\nA recompensa está no Diário [J]"), Localize("Missão cumprida")));
    }

    private void RecordQuestKill(ZoneDefinition zone, bool isElite)
    {
        if (RiftZones.IsRift(zone) || RiftZones.IsBossArena(zone) || TestGrounds.Contains(zone))
        {
            return;
        }

        _player.Character.Quests.RecordKill(zone, isElite);
    }

    private void RecordMechanic(MapMechanicSite site)
    {
        _contracts.RecordMechanic();
        if (site is GuardedChest)
        {
            _contracts.RecordStrongbox(site.RarityId);
        }
    }

    private SoundBoard CreateSoundBoard()
    {
        var soundBoard = new SoundBoard { Name = "SoundBoard" };
        AddChild(soundBoard);
        soundBoard.Initialize(_catalog.Audio);
        return soundBoard;
    }

    private MusicPlayer CreateMusicPlayer()
    {
        var musicPlayer = new MusicPlayer { Name = "MusicPlayer" };
        AddChild(musicPlayer);
        musicPlayer.Initialize(_catalog.Audio);
        return musicPlayer;
    }

    private HudServices CreateHudServices(LootGenerator lootGenerator)
    {
        _room.Initialize(_player.Character);
        _room.Presence.Initialize(_room, _player, _catalog);
        _room.Vitals.Initialize(_room, _player);
        _room.Horde.Initialize(_room, _horde, _navigator, _catalog, _player);
        _room.HordeSnapshots.Initialize(_room, _horde);
        _room.AllyStrikes.Initialize(_room, _horde, _player);
        _room.Echoes.Initialize(_room, _player, _catalog, _combatDirector);
        _room.BossFight.Initialize(_room, _hazards, _horde);
        _room.Mechanics.Initialize(_room, _navigator, _catalog, _lootSpawner);
        _mapMechanics.StrongboxPlaced += _room.Mechanics.Track;
        _mapMechanics.TreasureGranted += _room.Mechanics.ShareTreasure;
        _room.Trading.Initialize(_room, _player.Character, _catalog, _actions, _autosave.SavePendingChanges);
        _room.GroundItems.Initialize(_room, _lootSpawner, _player, _catalog, _actions, _autosave.SavePendingChanges);
        return new HudServices(
            new ItemForge(_catalog, lootGenerator, _random),
            new EssenceCrafter(_catalog, lootGenerator, _player.Character.Class),
            _stash,
            CreateCurrencyStash(),
            _wallet,
            _merchant,
            _room,
            _riftPlanner,
            _autosave.SavePendingChanges,
            _contracts,
            new HunterShop(_catalog, _player.Character, _wallet, lootGenerator),
            _actions,
            GameSession.Link?.OpenMarket(_catalog),
            GameSession.Link?.OpenChat(Guid.Parse(GameSession.SlotName)));
    }

    private AccountCurrencyStash CreateCurrencyStash()
    {
        var currencyStash = new AccountCurrencyStash(
            GameSession.Saves, _catalog, _autosave.TrySavePendingChanges);
        currencyStash.Reload(_player.Character);
        return currencyStash;
    }

    private void InitializePlayer()
    {
        var character = _autosave.LoadCharacter(_catalog);
        _player.Initialize(character, _catalog, CreateCommandSource());
        _player.Died += HandlePlayerDeath;
        _player.PortalRequested += OpenTownPortal;
        _horde.RegisterTarget(_player);
        _hazards.RegisterPlayer(_player);
        _combatDirector.RegisterPlayer(_player);
        character.LeveledUp += CelebrateLevel;
        character.ParagonLeveledUp += CelebrateParagonLevel;
    }

    private IPlayerCommandSource CreateCommandSource()
    {
        return MobilePlatform.IsActive ? new TouchCommandSource(_touchIntent, _horde) : new LocalPlayerInput();
    }

    private void TravelOnOwn(ZoneDefinition destination, bool isArrivingAtWaypoint)
    {
        if (!_groupTravel.CanEnterOnOwn(destination))
        {
            return;
        }

        TravelTo(destination, isArrivingAtWaypoint);
    }

    private void TravelTo(ZoneDefinition destination, bool isArrivingAtWaypoint)
    {
        Travel(() => _navigator.Enter(destination, isArrivingAtWaypoint));
    }

    private void DropFromInventory(ItemInstance item)
    {
        if (_actions.IsBusy)
        {
            _player.RaiseMessage(Localize("Espere o servidor responder"));
            return;
        }

        if (_room.GroundItems.IsSharing)
        {
            _room.GroundItems.Offer(item);
            return;
        }

        _player.Character.Drop(item);
    }

    private void DropNearPlayer(ItemInstance item)
    {
        _lootSpawner.DropNear(_player, item);
        _autosave.SavePendingChanges();
    }

    private void ChangeDifficulty(DifficultyDefinition difficulty)
    {
        Travel(() =>
        {
            _navigator.DiscardSuspendedZone();
            _navigator.Enter(_player.Character.World.SelectDifficulty(difficulty), true);
        });
    }

    private void Travel(Action changeZone)
    {
        if (_player.IsTraveling)
        {
            return;
        }

        _player.IsTraveling = true;
        _hud.PlayTransition(() =>
        {
            changeZone();
            _player.IsTraveling = false;
        });
    }

    private void ConnectVisuals()
    {
        var sceneGrade = new SceneGrade();
        AddChild(sceneGrade);
        sceneGrade.Initialize(_catalog.Visuals);
    }

    private void ConnectWeather()
    {
        var weatherLayer = new WeatherLayer();
        weatherLayer.Initialize(_catalog.Weathers);
        AddChild(weatherLayer);
        _navigator.ZoneEntered += zone => weatherLayer.Enter(zone.Definition);
    }

    private void HandleZoneEntered(Zone zone)
    {
        _companion.ReturnToPlayer();
        if (zone.Definition.IsTown)
        {
            _player.Character.PotionBelt.EndPotionEffects();
        }

        _hud.ShowZone(zone, _navigator.CurrentVisit);
        _story.DescribeZone(zone.Definition);
        _lootSpawner.UseZone(zone.Definition, _navigator.CurrentVisit);
        _groupTravel.HandleZoneEntered(zone);
        if (!zone.Definition.IsTown)
        {
            _hasLeftTown = true;
            return;
        }

        _player.Character.World.SettleIn(zone.Definition);
        RestockMerchant();
    }

    private void RestockMerchant()
    {
        if (!_hasLeftTown)
        {
            return;
        }

        _hasLeftTown = false;
        _actions.RunAsync(new RestockMerchant());
    }

    private void ConnectZone(Zone zone)
    {
        if (RiftZones.IsRift(zone.Definition) || RiftZones.IsBossArena(zone.Definition))
        {
            return;
        }

        ConnectWaypoint(zone);
        switch (zone.Definition.Kind)
        {
            case ZoneKind.Town:
                ConnectTown(zone);
                return;
            case ZoneKind.Hunt when TestGrounds.Contains(zone.Definition):
                PrepareTestGrounds(zone);
                return;
            case ZoneKind.Hunt:
                OpenExit(zone);
                PlaceMapMechanics(zone);
                PlaceMemoryStone(zone);
                return;
        }
    }

    private void PrepareTestGrounds(Zone zone)
    {
        OpenExit(zone);
        zone.RemoveWaypoint();
        for (var copy = 0; copy < TestGrounds.CopiesPerMechanic; copy++)
        {
            foreach (var mechanic in _catalog.MapMechanics.Mechanics)
            {
                _mapMechanics.Place(zone, mechanic, _navigator.CurrentVisit.Difficulty);
            }
        }

        var placedCount = zone.Mechanics.Count;
        _hud.Announce(Localize($"{zone.Definition.Name}: {placedCount} mecânicas de mapa (Tab mostra onde)"), RewardColor);
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!TestGrounds.IsAvailable || inputEvent is not InputEventKey { Pressed: true, Echo: false } keyEvent)
        {
            return;
        }

        if (keyEvent.Keycode != TestGrounds.OpenKey)
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        if (_room.IsOpen)
        {
            _hud.Announce(Localize("O Campo de Testes só abre fora da sala"), DangerColor);
            return;
        }

        TravelTo(_testGrounds.CreateZone(_player.Character.Level), false);
    }

    private void ConnectWaypoint(Zone zone)
    {
        if (zone.Waypoint is not { } waypoint)
        {
            return;
        }

        waypoint.SetActive(_player.Character.World.HasUnlocked(zone.Definition));
        waypoint.PlayerApproached += player => ActivateWaypoint(zone.Definition, waypoint, player);
        waypoint.PlayerApproached += _ => _hud.AllowTravel();
        waypoint.PlayerLeft += _hud.ForbidTravel;
        waypoint.Interacted += _hud.OpenWorldMap;
    }

    private void ConnectTown(Zone town)
    {
        town.Fountain!.PlayerApproached += RestAtFountain;
        town.Workbench!.Interacted += _hud.OpenForge;
        town.Workbench.PlayerLeft += _hud.CloseCounters;
        town.Stash!.Interacted += _hud.OpenStash;
        town.Stash.PlayerLeft += _hud.CloseCounters;
        town.MerchantStand!.Interacted += _hud.OpenMerchant;
        town.MerchantStand.PlayerLeft += _hud.CloseCounters;
        town.HunterStand!.Interacted += _hud.OpenHunter;
        town.HunterStand.PlayerLeft += _hud.CloseCounters;
        town.MarketStand!.Interacted += _hud.OpenMarket;
        town.MarketStand.PlayerLeft += _hud.CloseCounters;
        PlaceVillagers(town);
        _rifts.PlaceEntrance(town);
        if (_navigator.SuspendedDefinition is not { } suspendedDefinition)
        {
            return;
        }

        var portalPosition = ZoneLayout.ToPosition(town.Layout.WaypointCell!.Value) + ReturnPortalOffset;
        var returnPortal = town.OpenTownPortal(portalPosition);
        returnPortal.SetPrompt(Localize($"[F] Voltar para {suspendedDefinition.Name}"));
        returnPortal.Interacted += () => Travel(_navigator.ReturnThroughPortal);
    }

    private void PlaceVillagers(Zone town)
    {
        var quests = _player.Character.Quests;
        var chapter = quests.Chapters.FirstOrDefault(candidate => candidate.Act == town.Definition.Act);
        foreach (var definition in _catalog.Villagers.Villagers.Where(villager => villager.ChapterId == chapter?.Id))
        {
            var villager = new Villager();
            villager.Initialize(definition, quests);
            villager.Interacted += () => _hud.OpenJournal(chapter!);
            town.PlaceStoryLandmark(villager, town.Layout.WaypointCell!.Value + new Vector2I(definition.Column, definition.Row));
        }
    }

    private void PlaceMemoryStone(Zone zone)
    {
        var memories = _player.Character.Memories;
        if (memories.Memories.FirstOrDefault(memory => memory.ZoneId == zone.Definition.Id) is not { } memory
            || MemoryStoneSpots.Find(zone) is not { } cell)
        {
            return;
        }

        var stone = new MemoryStone();
        stone.Initialize(memory, memories.IsFound(memory));
        if (!stone.IsRead)
        {
            stone.Interacted += ReadStone;
        }

        zone.PlaceStoryLandmark(stone, cell);

        void ReadStone()
        {
            stone.Interacted -= ReadStone;
            stone.MarkRead();
            memories.Find(memory);
            _story.TellMemory(memory, memories);
        }
    }

    private void PlaceMapMechanics(Zone zone)
    {
        var visit = _navigator.CurrentVisit;
        if (!visit.ShouldPopulate(zone.Definition))
        {
            return;
        }

        _mapMechanics.Populate(zone, _player.Character.World, visit.Difficulty);
    }

    private void OpenExit(Zone zone)
    {
        var nextZone = FindNextZone(zone.Definition);
        var exit = zone.OpenExit(nextZone);
        exit.SetPrompt(Localize($"[F] Ir para {nextZone.Name}"));
        exit.Interacted += () => TravelOnOwn(nextZone, nextZone.IsTown);
    }

    private ZoneDefinition FindNextZone(ZoneDefinition definition)
    {
        return definition.NextZoneId is null
            ? _catalog.GetTownOfAct(definition.Act)
            : _catalog.GetZone(definition.NextZoneId);
    }

    private void OpenTownPortal(Player player)
    {
        if (_rifts.TryLeave())
        {
            return;
        }

        if (_horde.Boss is { IsAwake: true })
        {
            player.RaiseMessage(Localize("O portal não abre durante a luta"));
            return;
        }

        player.ChannelPortal(_catalog.TownPortal.ChannelSeconds, () => OpenTownPortalAt(player));
    }

    private void OpenTownPortalAt(Player player)
    {
        if (_horde.Boss is { IsAwake: true })
        {
            player.RaiseMessage(Localize("O portal não abre durante a luta"));
            return;
        }

        var zone = _navigator.CurrentZone;
        var town = _catalog.GetTownOfAct(zone.Definition.Act);
        var townPortal = zone.OpenTownPortal(player.GlobalPosition + TownPortalOffset);
        townPortal.SetPrompt(Localize($"[F] Voltar para {town.Name}"));
        townPortal.Interacted += () => Travel(() => _navigator.EnterTownThroughPortal(town));
        _effects.EmitBurst(player.GlobalPosition, RewardColor, 30, 300f);
    }

    private void ActivateWaypoint(ZoneDefinition definition, Waypoint waypoint, Player player)
    {
        if (!_groupTravel.IsAtOwnDifficulty || !player.Character.World.TryUnlock(definition))
        {
            return;
        }

        waypoint.SetActive(true);
        _effects.EmitBurst(waypoint.GlobalPosition, RewardColor, 50, 380f);
        _hud.Announce(Localize($"Waypoint ativado: {definition.Name}"), RewardColor);
    }

    private void RestAtFountain(Player player)
    {
        player.Vitals.RestoreAll();
        player.Character.PotionBelt.FillCharges();
        foreach (var potion in _catalog.Potions)
        {
            player.Character.RefillPotion(potion);
        }

        _effects.ShowText(
            player.GlobalPosition + Vector2.Up * 70f, Localize("Vida, mana e poções restauradas"), RewardColor, 18);
    }

    private void CelebrateForge(ItemInstance forgedItem)
    {
        var rarityColor = Color.FromHtml(_catalog.GetRarity(forgedItem.RarityId).ColorHex);
        _effects.EmitBurst(_navigator.CurrentZone.Workbench!.GlobalPosition, rarityColor, 45, 340f);
    }

    private void CelebrateLevel()
    {
        _effects.EmitBurst(_player.GlobalPosition, RewardColor, 40, 380f);
        _hud.Announce(Localize($"Nível {_player.Character.Level}!{DescribeNewSkills()}"), RewardColor);
    }

    private void CelebrateParagonLevel()
    {
        _effects.EmitBurst(_player.GlobalPosition, ParagonColor, 40, 380f);
        _hud.Announce(Localize($"Paragon {_player.Character.Paragon.Level}! +1 ponto na {_catalog.Paragon.TreeName} [C]"), ParagonColor);
    }

    private string DescribeNewSkills()
    {
        var newSkillNames = _player.Character.Skills.Trees
            .SelectMany(tree => tree.Nodes)
            .Where(node => node.RequiredLevel == _player.Character.Level)
            .Select(node => _catalog.FindSkill(node.Id)?.Name)
            .OfType<string>()
            .ToList();
        return newSkillNames.Count == 0 ? string.Empty : Localize($"\nNova magia: {string.Join(Localize(" ou "), newSkillNames)}");
    }

    private void HandleEnemyDeath(Enemy enemy, DamageHit hit)
    {
        _rifts.HandleEnemyDeath(enemy);
        RecordQuestKill(_navigator.CurrentZone.Definition, enemy.IsElite);
        if (enemy.IsElite)
        {
            _contracts.RecordElite();
        }

        if (!TestGrounds.Contains(_navigator.CurrentZone.Definition))
        {
            _player.Character.Bestiary.RecordKill(enemy.Definition.Id);
        }

        if (enemy is not Boss boss)
        {
            return;
        }

        var zone = _navigator.CurrentZone;
        _story.TellDefeat(boss);
        RecordLairForContracts(zone.Definition);
        _hazards.Clear();
        _lootSpawner.DropBossReward(boss);
        var progress = _rifts.Complete(boss) ?? _riftBosses.Complete(boss) ?? CompleteLair(zone.Definition);
        _hud.Announce(Localize($"{boss.Definition.Name}: vitória!\n{progress}"), BossColor);
        _autosave.SavePendingChanges();
        Callable.From(() =>
        {
            _horde.ClearMinions();
            OpenExit(zone);
        }).CallDeferred();
    }

    private void RecordLairForContracts(ZoneDefinition zone)
    {
        if (zone.Kind != ZoneKind.Boss || RiftZones.IsBossArena(zone) || RiftZones.IsRift(zone))
        {
            return;
        }

        _contracts.RecordLair(zone.Act, _navigator.CurrentVisit.Difficulty.Id);
    }

    private string CompleteLair(ZoneDefinition lair)
    {
        if (!_groupTravel.IsAtOwnDifficulty)
        {
            return Localize("Vitória em outra dificuldade: seu progresso não muda");
        }

        UnlockNextTown(lair);
        return DescribeLairProgress(lair) + DescribeMechanicUnlock(lair.Act);
    }

    private string DescribeLairProgress(ZoneDefinition lair)
    {
        if (lair != _catalog.FinalLair)
        {
            return Localize($"O caminho para o Ato {lair.Act + 1} está aberto");
        }

        return _player.Character.World.ClearDifficulty() is { } nextDifficulty
            ? Localize($"Dificuldade {nextDifficulty.Name} liberada no mapa do mundo")
            : Localize($"Você venceu a dificuldade {_player.Character.World.Difficulty.Name}");
    }

    private string DescribeMechanicUnlock(int act)
    {
        if (_player.Character.World.UnlockMechanicOf(act) is not { } mechanic)
        {
            return string.Empty;
        }

        var place = _catalog.GetZone(mechanic.ZoneId).Name;
        if (mechanic.MinimumDifficultyId is { } difficultyId)
        {
            place += Localize($", a partir do {_catalog.GetDifficultyOrDefault(difficultyId).Name}");
        }

        return Localize($"\nNova mecânica: {mechanic.Name}. {mechanic.Description}"
            + $"\nOnde: {place} (marcado no mapa do mundo)");
    }

    private void UnlockNextTown(ZoneDefinition lair)
    {
        if (lair.NextZoneId is not { } nextTownId)
        {
            return;
        }

        _player.Character.World.TryUnlock(_catalog.GetZone(nextTownId));
    }

    public override void _PhysicsProcess(double delta)
    {
        _bossChargeTracker.Track(_horde.Boss);
        _story.ListenTo(_horde.Boss);
        _rifts.Tick((float)delta);
    }

    private void HandlePlayerDeath(Player player)
    {
        if (_rifts.HandleDeath())
        {
            GetTree().CreateTimer(RespawnDelaySeconds).Timeout += RespawnInRift;
            return;
        }

        var message = _groupTravel.IsInGroupMap ? Localize("Você morreu\nVolte ao grupo pelo portal da cidade") : Localize("Você morreu");
        _hud.Announce(message, DangerColor);
        GetTree().CreateTimer(RespawnDelaySeconds).Timeout += ReturnAfterDeath;
    }

    private void RespawnInRift()
    {
        _rifts.Respawn();
    }

    private void ReturnAfterDeath()
    {
        var town = _catalog.GetTownOfAct(_navigator.CurrentZone.Definition.Act);
        if (!_groupTravel.IsInGroupMap)
        {
            TravelTo(town, false);
            return;
        }

        ResetBossIfGroupIsGone();
        Travel(() => _navigator.EnterTownThroughPortal(town));
    }

    private void ResetBossIfGroupIsGone()
    {
        var isGroupGone = _room.Horde.IsLeading && _room.Presence.NearbyPlayers.Count == 0;
        if (!isGroupGone || _horde.Boss is not { IsAlive: true } boss)
        {
            return;
        }

        _horde.ClearMinions();
        _hazards.Clear();
        boss.ResetFight();
    }
}
