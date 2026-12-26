using Godot;

namespace ArpgBase.World;

public static class WorldLabel
{
    private const int FontSize = 15;
    private const int LayerIndex = 5;

    public static Label Create(Vector2 size)
    {
        var label = new Label
        {
            Size = size,
            CustomMinimumSize = new Vector2(size.X, 0f),
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = LayerIndex,
            Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded }
        };
        label.AddThemeFontSizeOverride("font_size", FontSize);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 6);
        return label;
    }
}
