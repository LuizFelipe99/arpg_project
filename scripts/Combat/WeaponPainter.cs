using Godot;

namespace ArpgBase.Combat;

public static class WeaponPainter
{
    private static readonly Color Outline = new(0.14f, 0.09f, 0.06f);
    private static readonly Color Wood = new(0.42f, 0.29f, 0.17f);
    private static readonly Color Steel = new(0.8f, 0.83f, 0.87f);
    private static readonly Color SteelEdge = new(0.95f, 0.97f, 1f);

    private static readonly Vector2[] AxeHead =
    [
        new(4f, -3f), new(14f, -14f), new(20f, -4f), new(20f, 4f), new(14f, 14f), new(4f, 3f)
    ];

    private static readonly Vector2[] AxeEdge = [new(16f, -10f), new(20f, -3f), new(20f, 3f), new(16f, 10f)];
    private static readonly Vector2[] WispTail = [new(-6f, -2f), new(6f, -2f), new(0f, -22f)];
    private static readonly Vector2[] Drop = [new(0f, -12f), new(6f, 0f), new(4f, 5f), new(0f, 7f), new(-4f, 5f), new(-6f, 0f)];

    public static void PaintAxe(CanvasItem canvas, float scale)
    {
        canvas.DrawLine(new Vector2(-20f * scale, 0f), new Vector2(18f * scale, 0f), Outline, 6f * scale);
        canvas.DrawLine(new Vector2(-19f * scale, 0f), new Vector2(17f * scale, 0f), Wood, 3.2f * scale);
        var head = AxeHead.Select(point => point * scale).ToArray();
        PolygonMeshCache.Draw(canvas, AxeHead, Vector2.Zero, 0f, scale, Steel);
        canvas.DrawPolyline([.. head, head[0]], Outline, 1.6f);
        canvas.DrawPolyline(AxeEdge.Select(point => point * scale).ToArray(), SteelEdge, 1.6f);
    }

    public static void PaintWisp(CanvasItem canvas, float scale, ElementPalette palette)
    {
        PolygonMeshCache.Draw(canvas, WispTail, Vector2.Zero, 0f, scale, new Color(palette.Main, 0.55f));
        canvas.DrawCircle(Vector2.Zero, 8f * scale, palette.Edge);
        canvas.DrawCircle(Vector2.Zero, 6.5f * scale, palette.Main);
        canvas.DrawCircle(new Vector2(-2f * scale, -2f * scale), 2.6f * scale, palette.Core);
    }

    public static void PaintDrop(CanvasItem canvas, float scale, ElementPalette palette)
    {
        var drop = Drop.Select(point => point * scale).ToArray();
        PolygonMeshCache.Draw(canvas, Drop, Vector2.Zero, 0f, scale, palette.Main);
        canvas.DrawPolyline([.. drop, drop[0]], palette.Edge, 1.6f);
        canvas.DrawCircle(new Vector2(-2f * scale, 0f), 1.6f * scale, palette.Core);
    }
}
