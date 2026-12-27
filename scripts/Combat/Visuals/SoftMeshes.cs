using Godot;

namespace ArpgBase.Combat.Visuals;

public static class SoftMeshes
{
    private const int CircleSteps = 48;
    private const int RibbonSteps = 20;
    private const float RibbonSweep = 2.3f;
    private const float RibbonHeadSharpness = 6f;
    private const float RibbonHalfWidth = 0.13f;
    private const float RibbonEdgeOpacity = 0.15f;
    private const float RingInnerRadius = 0.86f;
    private const float RingMiddleRadius = 0.95f;
    private const float GlowBodyRadius = 0.5f;
    private const float GlowBodyOpacity = 0.45f;

    private static readonly Lazy<ArrayMesh> Glow = new(BuildGlow);
    private static readonly Lazy<ArrayMesh> Ring = new(BuildRing);
    private static readonly Lazy<ArrayMesh> Ribbon = new(BuildRibbon);
    private static readonly Lazy<ArrayMesh> Streak = new(BuildStreak);

    public static void DrawGlow(CanvasItem canvas, Vector2 position, float radius, Color color)
    {
        canvas.DrawMesh(Glow.Value, null, new Transform2D(0f, Vector2.One * radius, 0f, position), color);
    }

    public static void DrawRing(CanvasItem canvas, Vector2 position, float radius, Color color)
    {
        canvas.DrawMesh(Ring.Value, null, new Transform2D(0f, Vector2.One * radius, 0f, position), color);
    }

    public static void DrawRibbon(CanvasItem canvas, float radius, float headAngle, Color color, float side = 1f)
    {
        canvas.DrawMesh(
            Ribbon.Value, null, new Transform2D(headAngle, new Vector2(radius, radius * side), 0f, Vector2.Zero), color);
    }

    public static void DrawStreak(CanvasItem canvas, Vector2 tail, Vector2 head, float width, Color color)
    {
        var length = tail.DistanceTo(head);
        if (length < 1f)
        {
            return;
        }

        canvas.DrawMesh(
            Streak.Value, null, new Transform2D(tail.AngleToPoint(head), new Vector2(length, width), 0f, tail), color);
    }

    private static ArrayMesh BuildGlow()
    {
        return BuildRings([(0f, 1f), (GlowBodyRadius, GlowBodyOpacity), (1f, 0f)]);
    }

    private static ArrayMesh BuildRing()
    {
        return BuildRings([(RingInnerRadius, 0f), (RingMiddleRadius, 1f), (1f, 0f)]);
    }

    private static ArrayMesh BuildRings(IReadOnlyList<(float Radius, float Opacity)> loops)
    {
        var rows = new List<Row>();
        for (var stepIndex = 0; stepIndex <= CircleSteps; stepIndex++)
        {
            var direction = Vector2.FromAngle(Mathf.Tau * stepIndex / CircleSteps);
            rows.Add(new Row(
                direction * loops[0].Radius,
                direction * loops[1].Radius,
                direction * loops[2].Radius,
                loops[0].Opacity,
                loops[1].Opacity,
                loops[2].Opacity));
        }

        return BuildBand(rows);
    }

    private static ArrayMesh BuildRibbon()
    {
        var rows = new List<Row>();
        for (var stepIndex = 0; stepIndex <= RibbonSteps; stepIndex++)
        {
            var fade = 1f - (float)stepIndex / RibbonSteps;
            var direction = Vector2.FromAngle(-RibbonSweep * (1f - fade));
            var halfWidth = RibbonHalfWidth * fade * Mathf.Min(1f, (1f - fade) * RibbonHeadSharpness);
            var middle = 1f - RibbonHalfWidth;
            var edgeOpacity = fade * RibbonEdgeOpacity;
            rows.Add(new Row(
                direction * (middle - halfWidth),
                direction * middle,
                direction * (middle + halfWidth),
                edgeOpacity,
                fade,
                edgeOpacity));
        }

        return BuildBand(rows);
    }

    private static ArrayMesh BuildStreak()
    {
        return BuildBand(
        [
            new Row(new(0f, 0f), new(0f, 0f), new(0f, 0f), 0f, 0f, 0f),
            new Row(new(0.8f, -0.5f), new(0.8f, 0f), new(0.8f, 0.5f), 0.1f, 0.9f, 0.1f),
            new Row(new(1f, 0f), new(1f, 0f), new(1f, 0f), 1f, 1f, 1f)
        ]);
    }

    private static ArrayMesh BuildBand(IReadOnlyList<Row> rows)
    {
        var points = new List<Vector2>();
        var colors = new List<Color>();
        var indices = new List<int>();
        foreach (var row in rows)
        {
            points.AddRange([row.Inner, row.Middle, row.Outer]);
            colors.AddRange([Fade(row.InnerOpacity), Fade(row.MiddleOpacity), Fade(row.OuterOpacity)]);
        }

        for (var rowIndex = 0; rowIndex < rows.Count - 1; rowIndex++)
        {
            var first = rowIndex * 3;
            foreach (var corner in new[] { first, first + 1 })
            {
                indices.AddRange([corner, corner + 1, corner + 3, corner + 1, corner + 4, corner + 3]);
            }
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = colors.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    private static Color Fade(float opacity) => new(1f, 1f, 1f, opacity);

    private readonly record struct Row(
        Vector2 Inner,
        Vector2 Middle,
        Vector2 Outer,
        float InnerOpacity,
        float MiddleOpacity,
        float OuterOpacity);
}
