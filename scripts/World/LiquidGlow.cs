using Godot;

namespace ArpgBase.World;

public static class LiquidGlow
{
    public const uint PhysicsLayer = 16;

    private const int GlowSpacing = 7;
    private const int MaximumGlowCount = 48;
    private const float GlowEnergy = 0.7f;
    private const float GlowTextureScale = 2.2f;
    private const int GlowTextureSize = 256;

    public static IEnumerable<PointLight2D> Create(ZoneLayout layout, LiquidFeature liquid)
    {
        var texture = CreateGlowTexture();
        var color = Color.FromHtml(liquid.GlowColor);
        return layout.LiquidCells
            .GroupBy(cell => new Vector2I(cell.X / GlowSpacing, cell.Y / GlowSpacing))
            .Select(group => group.OrderBy(cell => cell.X + cell.Y).ElementAt(group.Count() / 2))
            .Take(MaximumGlowCount)
            .Select(cell => new PointLight2D
            {
                Position = ZoneLayout.ToPosition(cell),
                Texture = texture,
                TextureScale = GlowTextureScale,
                Color = color,
                Energy = GlowEnergy
            });
    }

    private static GradientTexture2D CreateGlowTexture()
    {
        var gradient = new Gradient
        {
            Offsets = [0f, 0.45f, 1f],
            Colors = [new Color(1f, 1f, 1f), new Color(0.3f, 0.3f, 0.3f), new Color(0f, 0f, 0f)]
        };
        return new GradientTexture2D
        {
            Gradient = gradient,
            Width = GlowTextureSize,
            Height = GlowTextureSize,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1f, 0.5f)
        };
    }
}
