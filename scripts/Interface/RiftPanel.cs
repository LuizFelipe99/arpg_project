using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using ArpgBase.Players;
using ArpgBase.Rifts;
using Godot;

namespace ArpgBase.Interface;

public partial class RiftPanel : PanelContainer
{
    private const int FontSize = 14;
    private const float TextWidth = 380f;
    private const float MechanicsScrollHeight = 120f;

    private static readonly Vector2 StepButtonSize = new(40f, 34f);
    private static readonly Vector2 SingleFightButtonSize = new(320f, 40f);
    private static readonly Vector2 SharedFightButtonSize = new(196f, 40f);
    private static readonly Color RecordColor = new(0.93f, 0.72f, 0.28f);
    private static readonly Color HintColor = InterfacePalette.Muted;
    private static readonly Color MechanicColor = InterfacePalette.Frost;
    private static readonly Color InactiveTabTint = new(0.6f, 0.6f, 0.66f);
    private static readonly Color TormentColor = new(0.95f, 0.45f, 0.62f);

    private readonly Label _recordLabel = CreateText(string.Empty);
    private readonly Label _levelLabel = CreateText(string.Empty);
    private readonly Label _detailsLabel = CreateText(string.Empty, HorizontalAlignment.Left);
    private readonly Label _hintLabel = CreateText(string.Empty);
    private readonly Button _lowerButton = CreateButton("−", StepButtonSize);
    private readonly Button _raiseButton = CreateButton("+", StepButtonSize);
    private readonly Button _openButton = CreateButton(string.Empty, new Vector2(320f, 40f));
    private readonly Button _levelsTab = CreateTab(Localize("Níveis"));
    private readonly Button _bossesTab = CreateTab(Localize("Chefes"));
    private readonly VBoxContainer _levelsPage = new();
    private readonly VBoxContainer _bossesPage = new();
    private readonly RiftBossPathView _bossPath = new();
    private readonly Label _bossTitleLabel = CreateText(string.Empty);
    private readonly Label _bossStatusLabel = CreateText(string.Empty);
    private readonly Label _bossMechanicsLabel = CreateText(string.Empty, HorizontalAlignment.Left);
    private readonly ScrollContainer _bossMechanicsScroll = new()
    {
        CustomMinimumSize = new Vector2(TextWidth + 16f, MechanicsScrollHeight),
        HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
    };
    private readonly Label _bossHintLabel = CreateText(string.Empty);
    private readonly Button _fightButton = CreateButton(string.Empty, SingleFightButtonSize);
    private readonly Button _tormentButton = CreateButton(string.Empty, SharedFightButtonSize);
    private readonly Label _tormentSummaryLabel = CreateText(string.Empty);
    private Func<RiftBossDefinition, RiftFightMode, string?> _findBossBlockReason = static (_, _) => null;

    private Character _character = null!;
    private RiftPlanner _planner = null!;
    private RiftRules _rules = null!;
    private Func<string?> _findBlockReason = null!;
    private int _selectedLevel = 1;

    private GameCatalog _catalog = null!;

    public event Action<int>? RiftRequested;
    public event Action<string, RiftFightMode>? BossRequested;

    public void Initialize(
        Character character, GameCatalog catalog, RiftPlanner planner, Func<string?> findBlockReason)
    {
        _character = character;
        _catalog = catalog;
        _planner = planner;
        _rules = catalog.Rifts;
        _findBlockReason = findBlockReason;
        CustomMinimumSize = new Vector2(420f, 0f);
        _bossPath.Initialize(character, catalog);
        BuildContent();
        _lowerButton.Pressed += () => SelectLevel(_selectedLevel - 1);
        _raiseButton.Pressed += () => SelectLevel(_selectedLevel + 1);
        _openButton.Pressed += RequestRift;
        _fightButton.Pressed += () => RequestBoss(false);
        _tormentButton.Pressed += () => RequestBoss(true);
        _levelsTab.Pressed += () => ShowPage(false);
        _bossesTab.Pressed += () => ShowPage(true);
        _bossPath.BossSelected += _ => RefreshBosses();
        VisibilityChanged += HandleVisibilityChanged;
    }

    public void SetBossRules(Func<RiftBossDefinition, RiftFightMode, string?> findBossBlockReason)
    {
        _findBossBlockReason = findBossBlockReason;
    }

    private static Button CreateTab(string text)
    {
        return new Button
        {
            Text = text,
            ToggleMode = true,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(150f, 32f)
        };
    }

    private static Label CreateText(string text, HorizontalAlignment alignment = HorizontalAlignment.Center)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = alignment,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(TextWidth, 0f)
        };
        label.AddThemeFontSizeOverride("font_size", FontSize);
        return label;
    }

    private static Button CreateButton(string text, Vector2 size)
    {
        return new Button { Text = text, FocusMode = FocusModeEnum.None, CustomMinimumSize = size };
    }

    private void BuildContent()
    {
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 10);
        var header = new PanelHeader();
        header.Initialize(Localize("Fendas"), Hide);
        content.AddChild(header);
        content.AddChild(CreateTabRow());
        BuildLevelsPage();
        BuildBossesPage();
        content.AddChild(_levelsPage);
        content.AddChild(_bossesPage);
        AddChild(content);
        ShowPage(false);
    }

    private HBoxContainer CreateTabRow()
    {
        var tabRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        tabRow.AddThemeConstantOverride("separation", 8);
        var tabGroup = new ButtonGroup();
        _levelsTab.ButtonGroup = tabGroup;
        _bossesTab.ButtonGroup = tabGroup;
        tabRow.AddChild(_levelsTab);
        tabRow.AddChild(_bossesTab);
        return tabRow;
    }

    private void BuildLevelsPage()
    {
        _levelsPage.AddThemeConstantOverride("separation", 10);
        _levelsPage.AddChild(CreateText(Localize("Mapas sorteados com monstros misturados. Encha a barra com abates, vença o guardião dentro do tempo e libere o próximo nível.")));
        _recordLabel.Modulate = RecordColor;
        _levelsPage.AddChild(_recordLabel);
        _levelsPage.AddChild(CreateLevelSelector());
        _levelsPage.AddChild(_detailsLabel);
        _hintLabel.Modulate = HintColor;
        _levelsPage.AddChild(_hintLabel);
        _levelsPage.AddChild(CreateCentered(_openButton));
    }

    private void BuildBossesPage()
    {
        _bossesPage.AddThemeConstantOverride("separation", 10);
        _bossesPage.AddChild(CreateText(Localize($"A cada {FindBossLevelStep()} níveis de Fenda vencidos, um chefe é liberado. Derrote-o para abrir os níveis seguintes.")));
        _bossesPage.AddChild(CreateCentered(_bossPath));
        _tormentSummaryLabel.Modulate = TormentColor;
        _bossesPage.AddChild(_tormentSummaryLabel);
        _bossTitleLabel.AddThemeFontSizeOverride("font_size", 18);
        _bossesPage.AddChild(_bossTitleLabel);
        _bossStatusLabel.Modulate = RecordColor;
        _bossesPage.AddChild(_bossStatusLabel);
        _bossMechanicsLabel.Modulate = MechanicColor;
        _bossMechanicsScroll.AddChild(_bossMechanicsLabel);
        _bossesPage.AddChild(_bossMechanicsScroll);
        _bossHintLabel.Modulate = HintColor;
        _bossesPage.AddChild(_bossHintLabel);
        var fightRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        fightRow.AddThemeConstantOverride("separation", 8);
        fightRow.AddChild(_fightButton);
        fightRow.AddChild(_tormentButton);
        _bossesPage.AddChild(fightRow);
    }

    private int FindBossLevelStep()
    {
        return _catalog.RiftBosses.Count > 0 ? _catalog.RiftBosses[0].UnlockRiftLevel : 5;
    }

    private static CenterContainer CreateCentered(Control control)
    {
        var center = new CenterContainer();
        center.AddChild(control);
        return center;
    }

    private void ShowPage(bool showsBosses)
    {
        _levelsTab.ButtonPressed = !showsBosses;
        _bossesTab.ButtonPressed = showsBosses;
        _levelsTab.Modulate = showsBosses ? InactiveTabTint : Colors.White;
        _bossesTab.Modulate = showsBosses ? Colors.White : InactiveTabTint;
        _levelsPage.Visible = !showsBosses;
        _bossesPage.Visible = showsBosses;
        if (showsBosses)
        {
            RefreshBosses();
        }

        Callable.From(ResetSize).CallDeferred();
    }

    private HBoxContainer CreateLevelSelector()
    {
        var selector = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        selector.AddThemeConstantOverride("separation", 12);
        _levelLabel.CustomMinimumSize = new Vector2(150f, 0f);
        _levelLabel.AutowrapMode = TextServer.AutowrapMode.Off;
        _levelLabel.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _levelLabel.AddThemeFontSizeOverride("font_size", 20);
        selector.AddChild(_lowerButton);
        selector.AddChild(_levelLabel);
        selector.AddChild(_raiseButton);
        return selector;
    }

    private void HandleVisibilityChanged()
    {
        if (!Visible)
        {
            return;
        }

        SelectLevel(_character.World.HighestOpenableRiftLevel);
        RefreshBosses();
        Callable.From(ResetSize).CallDeferred();
    }

    private void SelectLevel(int level)
    {
        _selectedLevel = Math.Clamp(level, 1, _character.World.HighestOpenableRiftLevel);
        Refresh();
    }

    private void Refresh()
    {
        var world = _character.World;
        _recordLabel.Text = world.HighestRiftLevel > 0
            ? Localize($"Maior nível vencido: {world.HighestRiftLevel}")
            : Localize("Nenhuma Fenda vencida ainda");
        _levelLabel.Text = Localize($"Nível {_selectedLevel}");
        _lowerButton.Disabled = _selectedLevel <= 1;
        _raiseButton.Disabled = _selectedLevel >= world.HighestOpenableRiftLevel;
        _detailsLabel.Text = DescribeLevel(_planner.Preview(_selectedLevel));
        var blockReason = _findBlockReason();
        _hintLabel.Text = blockReason ?? DescribeLevelHint(world);
        _openButton.Text = Localize($"Abrir Fenda nível {_selectedLevel}");
        _openButton.Disabled = blockReason is not null;
    }

    private string DescribeLevelHint(WorldProgress world)
    {
        var blockingBoss = world.FindBlockingRiftBoss();
        var isAtGate = blockingBoss is not null
            && _selectedLevel == world.HighestOpenableRiftLevel
            && world.HasUnlocked(blockingBoss);
        if (!isAtGate)
        {
            return Localize("Voltar à cidade no meio encerra a Fenda.");
        }

        var name = _catalog.GetEnemy(blockingBoss!.EnemyId).Name;
        return Localize($"Para abrir o nível {blockingBoss.UnlockRiftLevel + 1}, derrote {name} na aba Chefes.");
    }

    private void RefreshBosses()
    {
        RefreshTormentSummary();
        if (_bossPath.SelectedBoss is not { } boss)
        {
            _bossTitleLabel.Text = Localize("Nenhum chefe ainda");
            _bossStatusLabel.Text = string.Empty;
            _bossMechanicsLabel.Text = string.Empty;
            _bossHintLabel.Text = string.Empty;
            _fightButton.Visible = false;
            _tormentButton.Visible = false;
            return;
        }

        var world = _character.World;
        var name = _catalog.GetEnemy(boss.EnemyId).Name;
        var isUnlocked = world.HasUnlocked(boss);
        _bossTitleLabel.Text = isUnlocked ? name : Localize("Chefe bloqueado");
        _bossTitleLabel.Modulate = Color.FromHtml(boss.ColorHex);
        _bossStatusLabel.Text = DescribeBossStatus(boss, world);
        _bossMechanicsScroll.ScrollVertical = 0;
        _bossMechanicsScroll.Visible = isUnlocked;
        _bossMechanicsLabel.Text = isUnlocked
            ? DescribeMechanics(boss) + DescribeTormentMechanic(boss) + DescribeExclusiveDrops(boss)
            : string.Empty;
        RefreshFightButtons(boss, name, isUnlocked);
    }

    private void RefreshFightButtons(RiftBossDefinition boss, string name, bool isUnlocked)
    {
        var roomBlockReason = _findBlockReason();
        var fightMode = boss.IsFinal ? RiftFightMode.Final : RiftFightMode.Normal;
        var fightBlockReason = roomBlockReason ?? _findBossBlockReason(boss, fightMode);
        _bossHintLabel.Text = fightBlockReason ?? Localize("Sem tempo limite. Morrer leva você para a cidade.");
        _fightButton.Visible = true;
        _fightButton.Text = isUnlocked ? Localize($"Enfrentar {name.Split(',')[0]}") : DescribeLockedFight(boss);
        _fightButton.Disabled = fightBlockReason is not null;
        var keyCount = _character.TormentKeys.Count(TormentRules.FindKeyId(boss.Id));
        var tormentBlockReason = roomBlockReason ?? _findBossBlockReason(boss, RiftFightMode.Torment);
        _tormentButton.Visible = !boss.IsFinal && _character.World.HasReachedTorment;
        _fightButton.CustomMinimumSize = _tormentButton.Visible ? SharedFightButtonSize : SingleFightButtonSize;
        _tormentButton.Text = keyCount == 1 ? Localize("Tormento (1 chave)") : Localize($"Tormento ({keyCount} chaves)");
        _tormentButton.Disabled = tormentBlockReason is not null;
        _tormentButton.TooltipText = tormentBlockReason ?? Localize("Enfrentar no Tormento: gasta 1 Chave do Tormento deste chefe.");
    }

    private static string DescribeLockedFight(RiftBossDefinition boss)
    {
        return boss.IsFinal ? Localize("Junte os quatro Selos do Tormento") : Localize($"Vença a Fenda nível {boss.UnlockRiftLevel}");
    }

    private void RefreshTormentSummary()
    {
        var world = _character.World;
        _tormentSummaryLabel.Visible = world.HasReachedTorment;
        if (!world.HasReachedTorment)
        {
            return;
        }

        var keys = _catalog.RiftBosses.Select(boss =>
            $"{_catalog.GetEnemy(boss.EnemyId).Name.Split(',')[0]} {_character.TormentKeys.Count(TormentRules.FindKeyId(boss.Id))}");
        _tormentSummaryLabel.Text =
            Localize($"Tormento  •  Selos {world.TormentSealCount}/{_catalog.RiftBosses.Count}\nChaves: {string.Join("  ·  ", keys)}");
    }

    private string DescribeTormentMechanic(RiftBossDefinition boss)
    {
        return boss.TormentMechanic is { } mechanic && _character.World.HasReachedTorment
            ? Localize($"\n• {mechanic.Name} (Tormento): {mechanic.Description}")
            : string.Empty;
    }

    private static string DescribeMechanics(RiftBossDefinition boss)
    {
        return string.Join("\n", boss.Mechanics.Select(mechanic => $"• {mechanic.Name}: {mechanic.Description}"));
    }

    private string DescribeExclusiveDrops(RiftBossDefinition boss)
    {
        var uniques = _catalog.FindBossUniques(boss.EnemyId);
        if (uniques.Count == 0)
        {
            return string.Empty;
        }

        var lines = uniques.Select(DescribeExclusiveDrop);
        return Localize($"\n\nDrops exclusivos (também pelos fragmentos na mercadora):\n{string.Join("\n", lines)}")
            + DescribeHeroicDrops(boss)
            + DescribeBuildDrops(boss);
    }

    private string DescribeHeroicDrops(RiftBossDefinition boss)
    {
        var heroics = _catalog.FindBossHeroics(boss.EnemyId);
        return heroics.Count == 0
            ? string.Empty
            : Localize($"\nHeroicos, só na luta:\n{string.Join("\n", heroics.Select(DescribeExclusiveDrop))}");
    }

    private string DescribeBuildDrops(RiftBossDefinition boss)
    {
        var buildNames = _catalog.FindBossBuilds(boss.EnemyId).Select(build => build.Name).ToList();
        return buildNames.Count == 0 ? string.Empty : Localize($"\nItens de build: {string.Join(", ", buildNames)}");
    }

    private string DescribeExclusiveDrop(ItemDefinition unique)
    {
        var familyName = _catalog.GetFamily(_catalog.GetClassOrDefault(unique.ClassId)).Name;
        return _character.FoundUniqueIds.Contains(unique.Id)
            ? $"• {unique.Name} ({familyName}): {string.Join(" ", unique.Unique!.Effects.Select(effect => effect.Description))}"
            : Localize($"• ??? ({familyName}, ainda não encontrado)");
    }

    private string DescribeBossStatus(RiftBossDefinition boss, WorldProgress world)
    {
        if (boss.IsFinal)
        {
            return world.HasDefeated(boss)
                ? Localize("Derrotado  •  o topo das Fendas")
                : Localize($"Selos do Tormento: {world.TormentSealCount} de {_catalog.RiftBosses.Count}");
        }

        if (world.HasDefeated(boss))
        {
            var seal = world.HasTormentSeal(boss) ? Localize("  •  Selo do Tormento") : string.Empty;
            return Localize($"Derrotado  •  força da Fenda nível {boss.UnlockRiftLevel}{seal}");
        }

        return world.HasUnlocked(boss)
            ? Localize($"Liberado  •  libera a Fenda nível {boss.UnlockRiftLevel + 1}")
            : Localize($"Libera ao vencer a Fenda nível {boss.UnlockRiftLevel}");
    }

    private void RequestBoss(bool isTorment)
    {
        if (_bossPath.SelectedBoss is not { } boss)
        {
            return;
        }

        var mode = isTorment ? RiftFightMode.Torment : boss.IsFinal ? RiftFightMode.Final : RiftFightMode.Normal;
        if (_findBlockReason() is not null || _findBossBlockReason(boss, mode) is not null)
        {
            RefreshBosses();
            return;
        }

        Hide();
        BossRequested?.Invoke(boss.Id, mode);
    }

    private string DescribeLevel(RiftLevelPreview preview)
    {
        var lines = new List<string>
        {
            Localize($"Monstros nível {preview.MonsterLevel}"),
            Localize($"Vida dos monstros: +{preview.HealthBonus * 100f:0}% sobre o Inferno"),
            Localize($"Dano dos monstros: +{preview.DamageBonus * 100f:0}% sobre o Inferno"),
            Localize($"Raridade dos itens: +{preview.RarityBonus * 100f:0}% sobre o Inferno"),
            Localize($"Tempo: {RiftTexts.FormatTime(preview.TimeLimitSeconds)} (morrer custa {_rules.DeathPenaltySeconds:0} s)"),
            Localize($"Mecânicas no mapa: {preview.MechanicCount}"),
            preview.ModifierCount > 0
                ? Localize($"Regras sorteadas ao entrar: {preview.ModifierCount}")
                : Localize($"Regras sorteadas: a partir do nível {_rules.FindFirstModifierLevel()}")
        };
        return string.Join("\n", lines);
    }

    private void RequestRift()
    {
        if (_findBlockReason() is not null || !_character.World.CanOpenRift(_selectedLevel))
        {
            Refresh();
            return;
        }

        Hide();
        RiftRequested?.Invoke(_selectedLevel);
    }
}
