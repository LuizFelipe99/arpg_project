using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class ActiveBlessingBar : RichTextLabel
{
    private const float BarWidth = 900f;
    private const float BarTop = -142f;
    private const float BarHeight = 26f;
    private const int FontSize = 15;
    private const int OutlineSize = 6;
    private const string BlessingSeparator = "      ";
    private const string EffectSeparator = "  ";
    private const string NameColorHex = "f2e6c8";
    private const string TimeColorHex = "ffffff";

    private PotionBelt _belt = null!;

    public void Initialize(PotionBelt belt)
    {
        _belt = belt;
        BbcodeEnabled = true;
        ScrollActive = false;
        AutowrapMode = TextServer.AutowrapMode.Off;
        HorizontalAlignment = HorizontalAlignment.Center;
        MouseFilter = MouseFilterEnum.Ignore;
        AnchorLeft = 0.5f;
        AnchorRight = 0.5f;
        AnchorTop = 1f;
        AnchorBottom = 1f;
        OffsetLeft = -BarWidth / 2f;
        OffsetRight = BarWidth / 2f;
        OffsetTop = BarTop;
        OffsetBottom = BarTop + BarHeight;
        AddThemeFontSizeOverride("normal_font_size", FontSize);
        AddThemeConstantOverride("outline_size", OutlineSize);
        AddThemeColorOverride("font_outline_color", Colors.Black);
        Visible = false;
    }

    public override void _Process(double delta)
    {
        var description = DescribeBlessings();
        Visible = description.Length > 0;
        if (description == Text)
        {
            return;
        }

        Text = description;
    }

    private string DescribeBlessings()
    {
        var blessingGroups = _belt.ActiveBlessings.GroupBy(effect => effect.Name);
        return string.Join(BlessingSeparator, blessingGroups.Select(DescribeBlessing));
    }

    private string DescribeBlessing(IGrouping<string, EffectPotionDefinition> blessing)
    {
        var effects = string.Join(EffectSeparator, blessing.Select(DescribeEffect));
        var remainingSeconds = blessing.Max(_belt.GetRemainingSeconds);
        return $"[color=#{NameColorHex}]{blessing.Key}:[/color] {effects}  [color=#{TimeColorHex}]{FormatTime(remainingSeconds)}[/color]";
    }

    private static string DescribeEffect(EffectPotionDefinition effect)
    {
        return $"[color=#{effect.ColorHex}]{StatFormatter.Describe(new StatRoll(effect.Stat, effect.Bonus))}[/color]";
    }

    private static string FormatTime(float remainingSeconds)
    {
        var wholeSeconds = (int)MathF.Ceiling(remainingSeconds);
        return $"{wholeSeconds / 60}:{wholeSeconds % 60:00}";
    }
}
