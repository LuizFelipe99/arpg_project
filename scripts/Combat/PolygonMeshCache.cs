using Godot;

namespace ArpgBase.Combat;

public static class PolygonMeshCache
{
    private static readonly Dictionary<Vector2[], ArrayMesh> MeshesByOutline = new(ReferenceEqualityComparer.Instance);

    public static void Draw(CanvasItem canvas, Vector2[] outline, Vector2 position, float rotation, float scale, Color color)
    {
        canvas.DrawMesh(GetMesh(outline), null, new Transform2D(rotation, Vector2.One * scale, 0f, position), color);
    }

    private static ArrayMesh GetMesh(Vector2[] outline)
    {
        if (MeshesByOutline.TryGetValue(outline, out var cachedMesh))
        {
            return cachedMesh;
        }

        var mesh = BuildMesh(outline);
        MeshesByOutline[outline] = mesh;
        return mesh;
    }

    private static ArrayMesh BuildMesh(Vector2[] outline)
    {
        var indices = Geometry2D.TriangulatePolygon(outline);
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = outline;
        arrays[(int)Mesh.ArrayType.Color] = Enumerable.Repeat(Colors.White, outline.Length).ToArray();
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
