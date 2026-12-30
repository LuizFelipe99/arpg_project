using Godot;

namespace ArpgBase.Interface;

public static class FrameLabel
{
    private const int OutlineSize = 4;

    public static Label Create(Rect2 area, int fontSize, Color color)
    {
        var label = new Label
        {
            Position = area.Position,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", OutlineSize);
        label.Size = area.Size;
        return label;
    }

    public static string DescribeResource(float currentValue, float maximumValue)
    {
        return $"{Mathf.CeilToInt(currentValue)} / {Mathf.CeilToInt(maximumValue)}";
    }
}
