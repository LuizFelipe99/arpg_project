using Godot;

namespace ArpgBase.Combat.Visuals;

public static class ShapePainter
{
    private const float OutlineWidth = 2f;

    private static readonly Color Outline = new(0.12f, 0.08f, 0.06f);
    private static readonly Color Wood = new(0.42f, 0.29f, 0.17f);
    private static readonly Color DarkWood = new(0.3f, 0.2f, 0.12f);
    private static readonly Color Steel = new(0.72f, 0.76f, 0.82f);
    private static readonly Color BrightSteel = new(0.92f, 0.95f, 1f);
    private static readonly Color ShieldRed = new(0.66f, 0.2f, 0.16f);
    private static readonly Color ShieldCream = new(0.87f, 0.82f, 0.7f);
    private static readonly Color Gold = new(0.8f, 0.62f, 0.28f);

    private static readonly Vector2[] BladeShape = [new(-6f, -4f), new(20f, -4f), new(30f, 0f), new(20f, 4f), new(-6f, 4f)];
    private static readonly Vector2[] BladeLight = [new(-6f, -1.2f), new(20f, -1.2f), new(27f, 0f), new(-6f, 0.6f)];
    private static readonly Vector2[] Guard = [new(-9f, -9f), new(-5f, -9f), new(-5f, 9f), new(-9f, 9f)];
    private static readonly Vector2[] Shard = [new(-16f, 0f), new(-4f, -7f), new(26f, 0f), new(-4f, 7f)];
    private static readonly Vector2[] ShardLight = [new(-12f, -0.5f), new(-3f, -5f), new(22f, 0f)];
    private static readonly Vector2[] Crystal = [new(-7f, 0f), new(-5f, -20f), new(0f, -34f), new(6f, -18f), new(7f, 0f)];
    private static readonly Vector2[] CrystalLight = [new(-4f, -2f), new(-3f, -19f), new(0f, -30f), new(1f, -2f)];
    private static readonly Vector2[] HammerHead = [new(-17f, -11f), new(17f, -11f), new(17f, 9f), new(-17f, 9f)];
    private static readonly Vector2[] HammerLight = [new(-14f, -8f), new(14f, -8f), new(14f, -3f), new(-14f, -3f)];
    private static readonly Vector2[] TotemPost = [new(-13f, 14f), new(-15f, -56f), new(15f, -56f), new(13f, 14f)];
    private static readonly Vector2[] TotemShade = [new(4f, 12f), new(5f, -54f), new(13f, -54f), new(11f, 12f)];
    private static readonly Vector2[] TotemWing = [new(0f, -52f), new(30f, -68f), new(26f, -52f), new(32f, -44f), new(0f, -38f)];

    public static void PaintDagger(CanvasItem canvas)
    {
        canvas.DrawLine(new Vector2(-20f, 0f), new Vector2(-6f, 0f), Outline, 6f);
        canvas.DrawLine(new Vector2(-18f, 0f), new Vector2(-6f, 0f), Wood, 3f);
        PaintShape(canvas, BladeShape, Steel, Outline);
        Fill(canvas, BladeLight, BrightSteel);
        PaintShape(canvas, Guard, Gold, Outline);
    }

    public static void PaintShield(CanvasItem canvas)
    {
        canvas.DrawCircle(Vector2.Zero, 19f, Outline);
        canvas.DrawCircle(Vector2.Zero, 17f, Steel);
        canvas.DrawCircle(Vector2.Zero, 14.5f, ShieldCream);
        foreach (var quarter in new[] { 0f, Mathf.Pi })
        {
            canvas.DrawColoredPolygon(CreateQuarter(quarter), ShieldRed);
        }

        canvas.DrawCircle(Vector2.Zero, 6f, Outline);
        canvas.DrawCircle(Vector2.Zero, 4.5f, Steel);
        canvas.DrawCircle(new Vector2(-1.3f, -1.3f), 1.8f, BrightSteel);
    }

    public static void PaintShard(CanvasItem canvas, ElementPalette palette)
    {
        PaintShape(canvas, Shard, palette.Main, palette.Edge);
        Fill(canvas, ShardLight, palette.Core);
    }

    public static void PaintCrystal(CanvasItem canvas, ElementPalette palette)
    {
        PaintShape(canvas, Crystal, palette.Main, palette.Edge);
        Fill(canvas, CrystalLight, palette.Core);
    }

    public static void PaintHammer(CanvasItem canvas, ElementPalette palette)
    {
        canvas.DrawLine(new Vector2(0f, -42f), new Vector2(0f, -8f), palette.Edge, 8f);
        canvas.DrawLine(new Vector2(0f, -41f), new Vector2(0f, -8f), palette.Main, 4f);
        PaintShape(canvas, HammerHead, palette.Main, palette.Edge);
        Fill(canvas, HammerLight, palette.Core);
    }

    public static void PaintTotem(CanvasItem canvas, Color runeColor)
    {
        PaintShape(canvas, TotemWing, Wood, Outline);
        PaintShape(canvas, TotemWing.Select(point => new Vector2(-point.X, point.Y)).Reverse().ToArray(), Wood, Outline);
        PaintShape(canvas, TotemPost, Wood, Outline);
        Fill(canvas, TotemShade, DarkWood);
        canvas.DrawLine(new Vector2(-13f, -26f), new Vector2(13f, -26f), Outline, 3f);
        canvas.DrawLine(new Vector2(-13f, -4f), new Vector2(13f, -4f), Outline, 3f);
        foreach (var side in new[] { -1f, 1f })
        {
            canvas.DrawLine(new Vector2(side * 3f, -42f), new Vector2(side * 9f, -46f), runeColor, 3.5f);
            canvas.DrawLine(new Vector2(side * 3f, -13f), new Vector2(side * 9f, -17f), runeColor, 3f);
        }

        canvas.DrawLine(new Vector2(-6f, -33f), new Vector2(6f, -33f), runeColor, 3f);
        canvas.DrawLine(new Vector2(0f, 1f), new Vector2(0f, 9f), runeColor, 3f);
    }

    private static Vector2[] CreateQuarter(float startAngle)
    {
        const int stepCount = 6;
        var points = new Vector2[stepCount + 2];
        points[0] = Vector2.Zero;
        for (var stepIndex = 0; stepIndex <= stepCount; stepIndex++)
        {
            points[stepIndex + 1] = Vector2.FromAngle(startAngle + Mathf.Pi / 2f * stepIndex / stepCount) * 14.5f;
        }

        return points;
    }

    private static void PaintShape(CanvasItem canvas, Vector2[] outline, Color fill, Color border)
    {
        canvas.DrawColoredPolygon(outline, fill);
        canvas.DrawPolyline([.. outline, outline[0]], border, OutlineWidth);
    }

    private static void Fill(CanvasItem canvas, Vector2[] outline, Color color)
    {
        PolygonMeshCache.Draw(canvas, outline, Vector2.Zero, 0f, 1f, color);
    }
}
