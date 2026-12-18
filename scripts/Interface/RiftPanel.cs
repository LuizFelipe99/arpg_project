using ArpgBase.Players;
using ArpgBase.Rifts;
using Godot;

namespace ArpgBase.Interface;

public partial class RiftPanel : PanelContainer
{
    private const int FontSize = 14;
    private const float TextWidth = 380f;

    private static readonly Vector2 StepButtonSize = new(40f, 34f);
    private static readonly Color RecordColor = new(0.93f, 0.72f, 0.28f);
    private static readonly Color HintColor = new(0.7f, 0.68f, 0.78f);

    private readonly Label _recordLabel = CreateText(string.Empty);
    private readonly Label _levelLabel = CreateText(string.Empty);
    private readonly Label _detailsLabel = CreateText(string.Empty, HorizontalAlignment.Left);
    private readonly Label _hintLabel = CreateText(string.Empty);
    private readonly Button _lowerButton = CreateButton("−", StepButtonSize);
    private readonly Button _raiseButton = CreateButton("+", StepButtonSize);
    private readonly Button _openButton = CreateButton(string.Empty, new Vector2(320f, 40f));

    private Character _character = null!;
    private RiftPlanner _planner = null!;
    private RiftRules _rules = null!;
    private Func<string?> _findBlockReason = null!;
    private int _selectedLevel = 1;

    public event Action<int>? RiftRequested;

    public void Initialize(Character character, RiftPlanner planner, RiftRules rules, Func<string?> findBlockReason)
    {
        _character = character;
        _planner = planner;
        _rules = rules;
        _findBlockReason = findBlockReason;
        CustomMinimumSize = new Vector2(400f, 0f);
        BuildContent();
        _lowerButton.Pressed += () => SelectLevel(_selectedLevel - 1);
        _raiseButton.Pressed += () => SelectLevel(_selectedLevel + 1);
        _openButton.Pressed += RequestRift;
        VisibilityChanged += HandleVisibilityChanged;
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
        content.AddChild(CreateText("Mapas sorteados com monstros misturados. Encha a barra com abates, vença o guardião dentro do tempo e libere o próximo nível."));
        _recordLabel.Modulate = RecordColor;
        content.AddChild(_recordLabel);
        content.AddChild(CreateLevelSelector());
        content.AddChild(_detailsLabel);
        _hintLabel.Modulate = HintColor;
        content.AddChild(_hintLabel);
        var buttonRow = new CenterContainer();
        buttonRow.AddChild(_openButton);
        content.AddChild(buttonRow);
        AddChild(content);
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
        _hintLabel.Text = blockReason ?? "Voltar à cidade no meio encerra a Fenda.";
        _openButton.Text = $"Abrir Fenda nível {_selectedLevel}";
        _openButton.Disabled = blockReason is not null;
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
