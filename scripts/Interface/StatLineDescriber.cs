using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public static class StatLineDescriber
{
    private const float WeakQualityLimit = 0.34f;
    private const float NearMaximumQualityLimit = 0.85f;
    private const string QualityMark = "•";
    private const string RangeColorHex = InterfacePalette.MutedHex;
    private const string WeakColorHex = "a8665d";
    private const string GoodColorHex = "8fb879";
    private const string NearMaximumColorHex = "6cc4e8";
    private const string MaximumColorHex = "ffd466";

    public static string Describe(MeasuredStat measured, bool showsRange)
    {
        var text = StatFormatter.Describe(measured.Roll);
        if (measured.Bounds is not { HasSpread: true } bounds)
        {
            return text;
        }

        var value = measured.Roll.Value;
        var range = showsRange
            ? $" [color=#{RangeColorHex}]{StatFormatter.DescribeRange(measured.Roll.Stat, bounds)}[/color]"
            : string.Empty;
        var colorHex = SelectColorHex(bounds, value);
        var mark = measured.Tier is { } tier
            ? $" [color=#{tier.ColorHex}]{tier.Label}[/color]"
            : $" [color=#{colorHex}]{QualityMark}[/color]";
        return bounds.IsMaximum(value)
            ? $"[color=#{MaximumColorHex}]{text}[/color]{range}{mark}"
            : $"{text}{range}{mark}";
    }

    public static Color SelectQualityColor(float quality)
    {
        return Color.FromHtml(quality >= 1f ? MaximumColorHex : SelectColorHex(quality));
    }

    private static string SelectColorHex(StatBounds bounds, float value)
    {
        return bounds.IsMaximum(value) ? MaximumColorHex : SelectColorHex(bounds.MeasureQuality(value));
    }

    private static string SelectColorHex(float quality)
    {
        if (quality >= NearMaximumQualityLimit)
        {
            return NearMaximumColorHex;
        }

        return quality < WeakQualityLimit ? WeakColorHex : GoodColorHex;
    }
}
