using Godot;

namespace ArpgBase.World;

public sealed class SceneryPainter(ZoneLayout layout, SceneryDefinition scenery, Random random)
{
    private const int EdgeCombinationCount = 16;
    private const int WildFringeRow = 0;
    private const int GrassFringeRow = 1;

    private static readonly Vector2I[] EdgeOffsets =
        [Vector2I.Up, Vector2I.Right, Vector2I.Down, Vector2I.Left];

    private readonly SceneryPlanter _planter = new(layout, scenery, random);

    public IReadOnlyList<Sprite2D> Paint(Node2D ground, Node2D standingProps, Rect2I area)
    {
        ground.AddChild(CreateFringes());
        foreach (var detail in _planter.PlantDetails(area))
        {
            ground.AddChild(CreateSprite(detail));
        }

        var standingSprites = _planter.PlantStandingProps(area).Select(CreateSprite).ToList();
        foreach (var standingSprite in standingSprites)
        {
            standingProps.AddChild(standingSprite);
        }

        return standingSprites;
    }

    private TileMapLayer CreateFringes()
    {
        var fringeLayer = new TileMapLayer { TileSet = CreateFringeTileSet() };
        foreach (var cell in ZoneLayout.EnumerateCells(new Rect2I(0, 0, layout.Width, layout.Height)))
        {
            if (FindFringe(cell) is { } fringe)
            {
                fringeLayer.SetCell(cell, 0, fringe);
            }
        }

        return fringeLayer;
    }

    private TileSet CreateFringeTileSet()
    {
        var cellSize = Vector2I.One * ZoneLayout.CellSize;
        var source = new TileSetAtlasSource
        {
            Texture = GD.Load<Texture2D>(scenery.FringeTexturePath),
            TextureRegionSize = cellSize
        };
        for (var edges = 1; edges < EdgeCombinationCount; edges++)
        {
            source.CreateTile(new Vector2I(edges, WildFringeRow));
            source.CreateTile(new Vector2I(edges, GrassFringeRow));
        }

        var tileSet = new TileSet { TileSize = cellSize };
        tileSet.AddSource(source, 0);
        return tileSet;
    }

    private Vector2I? FindFringe(Vector2I cell)
    {
        if (!layout.IsWalkable(cell))
        {
            return null;
        }

        var wildEdges = CombineEdges(cell, _planter.IsWild);
        if (wildEdges > 0)
        {
            return new Vector2I(wildEdges, WildFringeRow);
        }

        if (!layout.PavedCells.Contains(cell))
        {
            return null;
        }

        var grassEdges = CombineEdges(cell, neighbor => !layout.PavedCells.Contains(neighbor));
        return grassEdges > 0 ? new Vector2I(grassEdges, GrassFringeRow) : null;
    }

    private static int CombineEdges(Vector2I cell, Func<Vector2I, bool> isOverflowing)
    {
        return Enumerable.Range(0, EdgeOffsets.Length)
            .Where(edgeIndex => isOverflowing(cell + EdgeOffsets[edgeIndex]))
            .Sum(edgeIndex => 1 << edgeIndex);
    }

    private Sprite2D CreateSprite(PlantedProp planted)
    {
        var texture = GD.Load<Texture2D>(planted.Prop.TexturePath);
        return new Sprite2D
        {
            Texture = texture,
            Position = planted.Position,
            Scale = Vector2.One * scenery.PropScale,
            Centered = false,
            Offset = new Vector2(-(texture.GetWidth() / 2), -texture.GetHeight()),
            FlipH = planted.IsMirrored
        };
    }
}
