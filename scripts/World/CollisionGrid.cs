using Godot;

namespace ArpgBase.World;

public static class CollisionGrid
{
    private const float HalfCell = ZoneLayout.CellSize / 2f;

    public static TileMapLayer Create(IEnumerable<Vector2I> blockedCells, uint physicsLayer)
    {
        var grid = new TileMapLayer { TileSet = CreateTileSet(physicsLayer), Visible = false };
        foreach (var cell in blockedCells)
        {
            grid.SetCell(cell, 0, Vector2I.Zero);
        }

        return grid;
    }

    private static TileSet CreateTileSet(uint physicsLayer)
    {
        var cellSize = Vector2I.One * ZoneLayout.CellSize;
        var source = new TileSetAtlasSource
        {
            Texture = new PlaceholderTexture2D { Size = cellSize },
            TextureRegionSize = cellSize
        };
        source.CreateTile(Vector2I.Zero);
        var tileSet = new TileSet { TileSize = cellSize };
        tileSet.AddPhysicsLayer();
        tileSet.SetPhysicsLayerCollisionLayer(0, physicsLayer);
        tileSet.SetPhysicsLayerCollisionMask(0, 0);
        tileSet.AddSource(source, 0);
        BlockCell(source.GetTileData(Vector2I.Zero, 0));
        return tileSet;
    }

    private static void BlockCell(TileData tileData)
    {
        tileData.AddCollisionPolygon(0);
        tileData.SetCollisionPolygonPoints(0, 0,
        [
            new Vector2(-HalfCell, -HalfCell), new Vector2(HalfCell, -HalfCell),
            new Vector2(HalfCell, HalfCell), new Vector2(-HalfCell, HalfCell)
        ]);
    }
}
