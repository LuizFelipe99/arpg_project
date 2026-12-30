using Godot;

namespace ArpgBase.Interface.Theming;

public static class SlotStyles
{
    private const int BorderWidth = 2;
    private const int CornerCut = 5;

    private static readonly Dictionary<(Color Tint, bool IsHighlighted), StyleBoxFlat> KnownStyles = [];

    public static StyleBoxFlat Find(Color tint, bool isHighlighted)
    {
        if (KnownStyles.TryGetValue((tint, isHighlighted), out var knownStyle))
        {
            return knownStyle;
        }

        return KnownStyles[(tint, isHighlighted)] = Create(tint, isHighlighted);
    }

    private static StyleBoxFlat Create(Color tint, bool isHighlighted)
    {
        var fill = InterfacePalette.Night.Lerp(tint, isHighlighted ? 0.34f : 0.2f);
        var style = new StyleBoxFlat
        {
            BgColor = fill with { A = 1f },
            BorderColor = isHighlighted ? tint.Lightened(0.35f) : tint.Darkened(0.2f),
            CornerDetail = 1
        };
        style.SetBorderWidthAll(BorderWidth);
        style.SetCornerRadiusAll(CornerCut);
        return style;
    }
}
