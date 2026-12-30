using ArpgBase.Core;
using Godot;

namespace ArpgBase.Combat.Visuals;

public enum EffectLayer
{
    Shade,
    Edge,
    Main,
    Core
}

public sealed class EffectSheet(string name, int frameCount, params EffectLayer[] layers)
{
    private const float LoopFramesPerSecond = 15f;

    private const float MinimumEdgeLuminance = 0.2f;
    private const float EdgeLift = 0.45f;
    private const float SoftenedCoreStrength = 0.35f;

    private static readonly Color Shade = new(0.13f, 0.1f, 0.12f);

    private readonly Lazy<Texture2D> _texture = new(() => GD.Load<Texture2D>($"res://assets/effects/spells/{name}.png"));

    public Texture2D Texture => _texture.Value;

    public void PaintLoop(
        CanvasItem canvas, Rect2 area, float elapsedSeconds, ElementPalette palette, float opacity = 1f, int offset = 0)
    {
        PaintFrame(canvas, area, ((int)(elapsedSeconds * LoopFramesPerSecond) + offset) % frameCount, palette, opacity);
    }

    public void PaintOnce(CanvasItem canvas, Rect2 area, float progress, ElementPalette palette, float opacity = 1f)
    {
        PaintFrame(canvas, area, Math.Clamp((int)(progress * frameCount), 0, frameCount - 1), SoftenFlash(palette), opacity);
    }

    public void PaintFrame(CanvasItem canvas, Rect2 area, int frameIndex, ElementPalette palette, float opacity = 1f)
    {
        var frameSize = Texture.GetSize() / new Vector2(frameCount, layers.Length);
        for (var layerIndex = 0; layerIndex < layers.Length; layerIndex++)
        {
            var region = new Rect2(new Vector2(frameIndex, layerIndex) * frameSize, frameSize);
            var color = FindColor(layers[layerIndex], palette);
            canvas.DrawTextureRectRegion(Texture, area, region, new Color(color, color.A * opacity));
        }
    }

    public static Rect2 Around(Vector2 center, float halfSize)
    {
        return new Rect2(center - Vector2.One * halfSize, Vector2.One * halfSize * 2f);
    }

    public static Rect2 Anchored(Vector2 anchor, Vector2 size, Vector2 anchorRatio)
    {
        return new Rect2(anchor - size * anchorRatio, size);
    }

    private static Color FindColor(EffectLayer layer, ElementPalette palette)
    {
        return layer switch
        {
            EffectLayer.Shade => Shade,
            EffectLayer.Edge => FindVisibleEdge(palette),
            EffectLayer.Main => palette.Main,
            _ => palette.Core
        };
    }

    private static ElementPalette SoftenFlash(ElementPalette palette)
    {
        return GameSettings.ReducesFlashes
            ? palette with { Core = palette.Main.Lerp(palette.Core, SoftenedCoreStrength) }
            : palette;
    }

    private static Color FindVisibleEdge(ElementPalette palette)
    {
        return palette.Edge.Luminance >= MinimumEdgeLuminance ? palette.Edge : palette.Edge.Lerp(palette.Main, EdgeLift);
    }
}
