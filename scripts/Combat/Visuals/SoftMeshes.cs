using Godot;

namespace ArpgBase.Combat.Visuals;

public static class SoftMeshes
{
    private const int RibbonSteps = 24;
    private const float RibbonSweep = 2.3f;
    private const float RibbonInnerRadius = 0.64f;
    private const float RibbonTipStart = 0.86f;
    private const float RibbonTipRadius = 0.97f;
    private const float StreakWidthScale = 1.35f;

    private static readonly Lazy<ArrayMesh> Ribbon = new(BuildRibbon);
    private static readonly Lazy<ArrayMesh> Streak = new(BuildStreak);

    public static void DrawGlow(CanvasItem canvas, Vector2 position, float radius, Color color)
    {
        canvas.DrawTextureRect(EffectSheets.Glow.Texture, EffectSheet.Around(position, radius), false, color);
    }

    public static void DrawRing(CanvasItem canvas, Vector2 position, float radius, Color color)
    {
        canvas.DrawTextureRect(EffectSheets.Ring.Texture, EffectSheet.Around(position, radius), false, color);
    }

    public static void DrawRibbon(CanvasItem canvas, float radius, float headAngle, Color color, float side = 1f)
    {
        canvas.DrawMesh(
            Ribbon.Value,
            EffectSheets.Blade.Texture,
            new Transform2D(headAngle, new Vector2(radius, radius * side), 0f, Vector2.Zero),
            color);
    }

    public static void DrawStreak(CanvasItem canvas, Vector2 tail, Vector2 head, float width, Color color)
    {
        var length = tail.DistanceTo(head);
        if (length < 1f)
        {
            return;
        }

        canvas.DrawMesh(
            Streak.Value,
            EffectSheets.Streak.Texture,
            new Transform2D(tail.AngleToPoint(head), new Vector2(length, width * StreakWidthScale), 0f, tail),
            color);
    }

    private static ArrayMesh BuildRibbon()
    {
        var rows = new List<Row>();
        for (var stepIndex = 0; stepIndex <= RibbonSteps; stepIndex++)
        {
            var along = (float)stepIndex / RibbonSteps;
            var direction = Vector2.FromAngle(-RibbonSweep * (1f - along));
            var innerRadius = Mathf.Lerp(RibbonInnerRadius, RibbonTipRadius, Mathf.SmoothStep(RibbonTipStart, 1f, along));
            rows.Add(new Row(direction * innerRadius, direction, along));
        }

        return BuildBand(rows);
    }

    private static ArrayMesh BuildStreak()
    {
        return BuildBand([new Row(new(0f, -0.5f), new(0f, 0.5f), 0f), new Row(new(1f, -0.5f), new(1f, 0.5f), 1f)]);
    }

    private static ArrayMesh BuildBand(IReadOnlyList<Row> rows)
    {
        var points = new List<Vector2>();
        var textureCoordinates = new List<Vector2>();
        var indices = new List<int>();
        foreach (var row in rows)
        {
            points.AddRange([row.Inner, row.Outer]);
            textureCoordinates.AddRange([new Vector2(row.Along, 0f), new Vector2(row.Along, 1f)]);
        }

        for (var rowIndex = 0; rowIndex < rows.Count - 1; rowIndex++)
        {
            var first = rowIndex * 2;
            indices.AddRange([first, first + 1, first + 2, first + 1, first + 3, first + 2]);
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = textureCoordinates.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    private readonly record struct Row(Vector2 Inner, Vector2 Outer, float Along);
}
