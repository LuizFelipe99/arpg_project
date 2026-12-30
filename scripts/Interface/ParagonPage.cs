using ArpgBase.Interface.Theming;
using ArpgBase.Paragon;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Interface;

public partial class ParagonPage : HBoxContainer
{
    private const float InfoColumnWidth = 300f;
    private const float ButtonHeight = 32f;
    private const int PageSpacing = 18;

    private static string UsageText => Localize("Clique investe 1, Shift + clique investe 5. Todo ramo começa no Despertar, no centro.");
    private static string LockedText => Localize("Chegue ao nível {0} para liberar o Paragon. A partir dele, cada nível de Paragon dá 1 ponto.");
    private static string DescriptionText =>
        Localize("Monte a sua Constelação para fortalecer as mecânicas de mapa: chance de aparecer a mais, raridade, intensidade e tesouro.");
    private const string MutedColor = InterfacePalette.MutedHex;

    private static readonly Color PointsColor = new(1f, 0.85f, 0.4f);
    private static readonly Color LockColor = new(0.85f, 0.55f, 0.45f);
    private static readonly Color DescriptionColor = InterfacePalette.Muted;
    private static readonly Color TitleColor = new(0.84f, 0.76f, 1f);
    private static readonly Color SectionTitleColor = InterfacePalette.Portal;

    private readonly Label _pointsLabel = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Label _lockLabel = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly RichTextLabel _bonusLabel = new()
    {
        BbcodeEnabled = true,
        FitContent = true,
        ScrollActive = false,
        SizeFlagsVertical = SizeFlags.ExpandFill
    };
    private readonly ParagonTreeView _treeView = new();
    private readonly Button _resetButton = new() { Text = Localize("Redistribuir paragon"), FocusMode = FocusModeEnum.None };

    private Character _character = null!;
    private IReadOnlyList<MapMechanicDefinition> _mechanics = [];

    public void Initialize(Character character, IReadOnlyList<MapMechanicDefinition> mechanics, SkillTooltip tooltip)
    {
        _character = character;
        _mechanics = mechanics;
        AddThemeConstantOverride("separation", PageSpacing);
        _treeView.Initialize(character, mechanics, tooltip);
        AddChild(CreateInfoColumn(character.Paragon.Rules.TreeName));
        AddChild(new VSeparator());
        var treeArea = new CenterContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        treeArea.AddChild(_treeView);
        AddChild(treeArea);
    }

    public void Refresh()
    {
        var paragon = _character.Paragon;
        _pointsLabel.Text = Localize($"Paragon {paragon.Level}/{paragon.Rules.MaximumLevel}\n"
            + $"Pontos: {paragon.AvailablePoints}   •   Investidos: {paragon.SpentPoints}");
        _lockLabel.Visible = !_character.IsAtMaximumLevel;
        _resetButton.Disabled = paragon.SpentPoints == 0;
        _bonusLabel.Text = string.Join("\n", _mechanics.Select(mechanic => DescribeBonus(mechanic, paragon)));
        _treeView.Refresh();
    }

    private static string DescribeBonus(MapMechanicDefinition mechanic, ParagonProgress paragon)
    {
        var boost = paragon.FindBoost(mechanic.Id);
        return Localize($"[color=#{mechanic.ColorHex}]{mechanic.Name}[/color]\n"
            + $"[color=#{MutedColor}]Aparecer a mais {boost.SpawnChance:P0}  •  Raridade +{boost.Rarity:P0}\n"
            + $"Intensidade +{boost.Intensity:P0}  •  Tesouro +{boost.Reward:P0}[/color]");
    }

    private VBoxContainer CreateInfoColumn(string treeName)
    {
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(InfoColumnWidth, 0f) };
        column.AddThemeConstantOverride("separation", 6);
        _pointsLabel.AddThemeColorOverride("font_color", PointsColor);
        _pointsLabel.AddThemeFontSizeOverride("font_size", 14);
        _lockLabel.AddThemeColorOverride("font_color", LockColor);
        _lockLabel.AddThemeFontSizeOverride("font_size", 13);
        _lockLabel.Text = string.Format(LockedText, Character.MaximumLevel);
        _bonusLabel.AddThemeFontSizeOverride("normal_font_size", 13);
        _resetButton.CustomMinimumSize = new Vector2(0f, ButtonHeight);
        _resetButton.AddThemeFontSizeOverride("font_size", 13);
        _resetButton.Pressed += _character.Paragon.Reset;
        column.AddChild(CreateLabel(treeName, 18, TitleColor));
        column.AddChild(CreateLabel(DescriptionText, 12, DescriptionColor));
        column.AddChild(_pointsLabel);
        column.AddChild(_lockLabel);
        column.AddChild(CreateLabel(Localize("Bônus ativos"), 16, SectionTitleColor));
        column.AddChild(_bonusLabel);
        column.AddChild(CreateLabel(UsageText, 11, DescriptionColor));
        column.AddChild(_resetButton);
        return column;
    }

    private static Label CreateLabel(string text, int fontSize, Color color)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = color };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        return label;
    }
}
