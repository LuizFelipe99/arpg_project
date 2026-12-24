using Godot;

namespace ArpgBase.Combat.Visuals;

public static class SigilPainter
{
    private const int MarkCount = 8;
    private const float Radius = 46f;
    private const float Flatness = 0.46f;
    private const float TurnSpeed = 0.7f;

    private static readonly Vector2[] Mark = [new(0f, -5f), new(4f, 0f), new(0f, 5f), new(-4f, 0f)];

    public static void Paint(CanvasItem canvas, ElementPalette palette, float elapsedSeconds, float growth)
    {
        var size = Mathf.Lerp(0.7f, 1f, growth);
        canvas.DrawSetTransform(Vector2.Zero, 0f, new Vector2(size, size * Flatness));
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, Radius * 1.3f, new Color(palette.Main, 0.35f));
        canvas.DrawArc(Vector2.Zero, Radius, 0f, Mathf.Tau, 48, new Color(palette.Main, 0.8f), 2.2f, true);
        canvas.DrawArc(Vector2.Zero, Radius * 0.72f, 0f, Mathf.Tau, 40, new Color(palette.Main, 0.55f), 1.5f, true);
        PaintTriangle(canvas, palette, elapsedSeconds * TurnSpeed);
        PaintTriangle(canvas, palette, elapsedSeconds * TurnSpeed + Mathf.Pi);
        for (var markIndex = 0; markIndex < MarkCount; markIndex++)
        {
            var angle = Mathf.Tau * markIndex / MarkCount - elapsedSeconds * TurnSpeed;
            PolygonMeshCache.Draw(
                canvas, Mark, Vector2.FromAngle(angle) * Radius * 0.86f, angle, 1f, new Color(palette.Core, 0.85f));
        }

        canvas.DrawSetTransform(Vector2.Zero);
    }

    private static void PaintTriangle(CanvasItem canvas, ElementPalette palette, float angle)
    {
        var points = new Vector2[4];
        for (var pointIndex = 0; pointIndex < points.Length; pointIndex++)
        {
            points[pointIndex] = Vector2.FromAngle(angle + Mathf.Tau * pointIndex / 3f) * Radius * 0.72f;
        }

        canvas.DrawPolyline(points, new Color(palette.Main, 0.6f), 1.5f, true);
    }
}
