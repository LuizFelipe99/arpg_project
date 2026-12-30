using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class MarketFilterChip : PanelContainer
{
    private const int FontSize = 13;
    private const int MaximumDigits = 5;
    private const float NumberWidth = 58f;

    private static readonly Color StatBorderColor = new(0.4f, 0.65f, 0.85f);
    private static readonly Color BaseBorderColor = new(0.75f, 0.6f, 0.3f);

    private readonly NumberField _minimumField = new();

    public event Action? MinimumChanged;
    public event Action<MarketFilterChip>? Removed;

    public MarketSuggestion Suggestion { get; private set; } = null!;

    public AffixRequirement? Affix => Suggestion.Stat is { } stat
        ? new AffixRequirement(stat, StatFormatter.ReadDisplayed(stat, _minimumField.Number ?? 0L))
        : null;

    public void Initialize(MarketSuggestion suggestion)
    {
        Suggestion = suggestion;
        AddThemeStyleboxOverride("panel", CreateStyle(suggestion.Stat is null ? BaseBorderColor : StatBorderColor));
        var label = new Label { Text = suggestion.Label };
        label.AddThemeFontSizeOverride("font_size", FontSize);
        var row = MarketControls.CreateRow(label);
        if (suggestion.Stat is { } stat)
        {
            AddMinimum(row, stat);
        }

        row.AddChild(MarketControls.CreateButton("X", () => Removed?.Invoke(this)));
        AddChild(row);
    }

    public void AskMinimum() => _minimumField.GrabFocus();

    private void AddMinimum(HBoxContainer row, StatType stat)
    {
        _minimumField.Initialize(Localize("mín."), NumberWidth, MaximumDigits, Localize("Valor mínimo do atributo. Vazio aceita qualquer valor."));
        _minimumField.NumberChanged += () => MinimumChanged?.Invoke();
        row.AddChild(_minimumField);
        if (!StatFormatter.IsPercentage(stat))
        {
            return;
        }

        var unitLabel = new Label { Text = "%" };
        unitLabel.AddThemeFontSizeOverride("font_size", FontSize);
        row.AddChild(unitLabel);
    }

    private static StyleBoxFlat CreateStyle(Color borderColor)
    {
        var style = new StyleBoxFlat
        {
            BgColor = InterfacePalette.Raised,
            BorderColor = borderColor,
            ContentMarginLeft = 8f,
            ContentMarginRight = 3f,
            ContentMarginTop = 2f,
            ContentMarginBottom = 2f
        };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(4);
        return style;
    }
}
