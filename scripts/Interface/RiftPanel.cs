using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using ArpgBase.Rifts;
using Godot;

namespace ArpgBase.Interface;

public partial class RiftPanel : PanelContainer
{
    private const int FontSize = 14;
    private const float TextWidth = 380f;
    private const float MechanicsScrollHeight = 150f;

    private static readonly Vector2 StepButtonSize = new(40f, 34f);
    private static readonly Color RecordColor = new(0.93f, 0.72f, 0.28f);
    private static readonly Color HintColor = new(0.7f, 0.68f, 0.78f);
    private static readonly Color MechanicColor = new(0.92f, 0.86f, 0.78f);
    private static readonly Color InactiveTabTint = new(0.6f, 0.6f, 0.66f);

    private readonly Label _recordLabel = CreateText(string.Empty);
    private readonly Label _levelLabel = CreateText(string.Empty);
    private readonly Label _detailsLabel = CreateText(string.Empty, HorizontalAlignment.Left);
    private readonly Label _hintLabel = CreateText(string.Empty);
    private readonly Button _lowerButton = CreateButton("−", StepButtonSize);
    private readonly Button _raiseButton = CreateButton("+", StepButtonSize);
    private readonly Button _openButton = CreateButton(string.Empty, new Vector2(320f, 40f));
    private readonly Button _levelsTab = CreateTab("Níveis");
    private readonly Button _bossesTab = CreateTab("Chefes");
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
    private readonly Button _fightButton = CreateButton(string.Empty, new Vector2(320f, 40f));

    private Character _character = null!;
    private RiftPlanner _planner = null!;
    private RiftRules _rules = null!;
    private Func<string?> _findBlockReason = null!;
    private int _selectedLevel = 1;

    private GameCatalog _catalog = null!;

    public event Action<int>? RiftRequested;
    public event Action<string>? BossRequested;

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
        _fightButton.Pressed += RequestBoss;
        _levelsTab.Pressed += () => ShowPage(false);
        _bossesTab.Pressed += () => ShowPage(true);
        _bossPath.BossSelected += _ => RefreshBosses();
        VisibilityChanged += HandleVisibilityChanged;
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
        header.Initialize("Fendas", Hide);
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
        _levelsPage.AddChild(CreateText("Mapas sorteados com monstros misturados. Encha a barra com abates, vença o guardião dentro do tempo e libere o próximo nível."));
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
        _bossesPage.AddChild(CreateText($"A cada {FindBossLevelStep()} níveis de Fenda vencidos, um chefe é liberado. Derrote-o para abrir os níveis seguintes."));
        _bossesPage.AddChild(CreateCentered(_bossPath));
        _bossTitleLabel.AddThemeFontSizeOverride("font_size", 18);
        _bossesPage.AddChild(_bossTitleLabel);
        _bossStatusLabel.Modulate = RecordColor;
        _bossesPage.AddChild(_bossStatusLabel);
        _bossMechanicsLabel.Modulate = MechanicColor;
        _bossMechanicsScroll.AddChild(_bossMechanicsLabel);
        _bossesPage.AddChild(_bossMechanicsScroll);
        _bossHintLabel.Modulate = HintColor;
        _bossesPage.AddChild(_bossHintLabel);
        _bossesPage.AddChild(CreateCentered(_fightButton));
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
            ? $"Maior nível vencido: {world.HighestRiftLevel}"
            : "Nenhuma Fenda vencida ainda";
        _levelLabel.Text = $"Nível {_selectedLevel}";
        _lowerButton.Disabled = _selectedLevel <= 1;
        _raiseButton.Disabled = _selectedLevel >= world.HighestOpenableRiftLevel;
        _detailsLabel.Text = DescribeLevel(_planner.Preview(_selectedLevel));
        var blockReason = _findBlockReason();
        _hintLabel.Text = blockReason ?? DescribeLevelHint(world);
        _openButton.Text = $"Abrir Fenda nível {_selectedLevel}";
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
            return "Voltar à cidade no meio encerra a Fenda.";
        }

        var name = _catalog.GetEnemy(blockingBoss!.EnemyId).Name;
        return $"Para abrir o nível {blockingBoss.UnlockRiftLevel + 1}, derrote {name} na aba Chefes.";
    }

    private void RefreshBosses()
    {
        if (_bossPath.SelectedBoss is not { } boss)
        {
            _bossTitleLabel.Text = "Nenhum chefe ainda";
            _bossStatusLabel.Text = string.Empty;
            _bossMechanicsLabel.Text = string.Empty;
            _bossHintLabel.Text = string.Empty;
            _fightButton.Visible = false;
            return;
        }

        var world = _character.World;
        var name = _catalog.GetEnemy(boss.EnemyId).Name;
        var isUnlocked = world.HasUnlocked(boss);
        _bossTitleLabel.Text = isUnlocked ? name : "Chefe bloqueado";
        _bossTitleLabel.Modulate = Color.FromHtml(boss.ColorHex);
        _bossStatusLabel.Text = DescribeBossStatus(boss, world);
        _bossMechanicsScroll.ScrollVertical = 0;
        _bossMechanicsScroll.Visible = isUnlocked;
        _bossMechanicsLabel.Text = isUnlocked ? DescribeMechanics(boss) + DescribeExclusiveDrops(boss) : string.Empty;
        var blockReason = _findBlockReason();
        _bossHintLabel.Text = blockReason ?? "Sem tempo limite. Morrer leva você para a cidade.";
        _fightButton.Visible = true;
        _fightButton.Text = isUnlocked ? $"Enfrentar {name.Split(',')[0]}" : $"Vença a Fenda nível {boss.UnlockRiftLevel}";
        _fightButton.Disabled = !isUnlocked || blockReason is not null;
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
        return $"\n\nDrops exclusivos (também pelos fragmentos na mercadora):\n{string.Join("\n", lines)}";
    }

    private string DescribeExclusiveDrop(ItemDefinition unique)
    {
        var familyName = _catalog.GetFamily(_catalog.GetClassOrDefault(unique.ClassId)).Name;
        return _character.FoundUniqueIds.Contains(unique.Id)
            ? $"• {unique.Name} ({familyName}): {unique.Unique!.Effect.Description}"
            : $"• ??? ({familyName}, ainda não encontrado)";
    }

    private static string DescribeBossStatus(RiftBossDefinition boss, WorldProgress world)
    {
        if (world.HasDefeated(boss))
        {
            return $"Derrotado  •  força da Fenda nível {boss.UnlockRiftLevel}";
        }

        return world.HasUnlocked(boss)
            ? $"Liberado  •  libera a Fenda nível {boss.UnlockRiftLevel + 1}"
            : $"Libera ao vencer a Fenda nível {boss.UnlockRiftLevel}";
    }

    private void RequestBoss()
    {
        if (_bossPath.SelectedBoss is not { } boss || _findBlockReason() is not null || !_character.World.HasUnlocked(boss))
        {
            RefreshBosses();
            return;
        }

        Hide();
        BossRequested?.Invoke(boss.Id);
    }

    private string DescribeLevel(RiftLevelPreview preview)
    {
        var lines = new List<string>
        {
            $"Monstros nível {preview.MonsterLevel}",
            $"Vida dos monstros: +{preview.HealthBonus * 100f:0}% sobre o Inferno",
            $"Dano dos monstros: +{preview.DamageBonus * 100f:0}% sobre o Inferno",
            $"Raridade dos itens: +{preview.RarityBonus * 100f:0}% sobre o Inferno",
            $"Tempo: {RiftTexts.FormatTime(preview.TimeLimitSeconds)} (morrer custa {_rules.DeathPenaltySeconds:0} s)",
            $"Mecânicas no mapa: {preview.MechanicCount}",
            preview.ModifierCount > 0
                ? $"Regras sorteadas ao entrar: {preview.ModifierCount}"
                : $"Regras sorteadas: a partir do nível {_rules.FindFirstModifierLevel()}"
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
