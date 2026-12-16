using Godot;

namespace ArpgBase.Combat;

public static class ArrowPainter
{
    private const float Length = 30f;
    private const float ShaftWidth = 2.4f;
    private const float OutlineWidth = 1.6f;

    private static readonly Color Outline = new(0.14f, 0.09f, 0.06f);
    private static readonly Color Wood = new(0.42f, 0.29f, 0.17f);
    private static readonly Color Steel = new(0.78f, 0.8f, 0.84f);
    private static readonly Color Feather = new(0.92f, 0.89f, 0.81f);

    public static void Paint(CanvasItem canvas, ProjectileSpec spec)
    {
        Paint(canvas, spec.VisualScale, spec.Palette, spec.IsInfused);
    }

    public static void Paint(CanvasItem canvas, float scale, ElementPalette palette, bool isInfused)
    {
        var tail = -Length * 0.6f * scale;
        var neck = Length * 0.35f * scale;
        var shaft = isInfused ? palette.Edge : Wood;
        var head = isInfused ? palette.Main : Steel;
        var feather = isInfused ? palette.Main : Feather;
        if (isInfused)
        {
            var glow = new Color(palette.Main, 0.3f);
            canvas.DrawPolygon(
                [new Vector2(neck, -3f * scale), new Vector2(neck, 3f * scale), new Vector2(tail * 1.6f, 0f)],
                [glow, glow, new Color(palette.Main, 0f)]);
        }

        canvas.DrawLine(new Vector2(tail, 0f), new Vector2(neck, 0f), Outline, (ShaftWidth + OutlineWidth * 2f) * scale);
        canvas.DrawLine(new Vector2(tail, 0f), new Vector2(neck, 0f), shaft, ShaftWidth * scale);
        PaintShape(canvas, [new(neck - 1f, -3.6f * scale), new(neck + 7.5f * scale, 0f), new(neck - 1f, 3.6f * scale)], head);
        foreach (var side in new[] { -1f, 1f })
        {
            PaintShape(canvas,
            [
                new(tail, side * 1f),
                new(tail + 9f * scale, side * 1f),
                new(tail + 5f * scale, side * 4.8f * scale),
                new(tail - 2f * scale, side * 4.8f * scale)
            ], feather);
        }
    }

    private static void PaintShape(CanvasItem canvas, Vector2[] points, Color fill)
    {
        canvas.DrawColoredPolygon(points, fill);
        canvas.DrawPolyline([.. points, points[0]], Outline, OutlineWidth);
    }
}
