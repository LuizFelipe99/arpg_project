using Godot;

namespace ArpgBase.World;

public static class GroundAtlas
{
    private const int TexelsPerUnit = 2;
    private const int CellTexels = ZoneLayout.CellSize * TexelsPerUnit;
    private const int GutterTexels = 16;

    public static TileSet CreateTileSet() => new() { TileSize = Vector2I.One * CellTexels };

    public static TileSetAtlasSource CreateSource(string texturePath)
    {
        return new TileSetAtlasSource
        {
            Texture = GD.Load<Texture2D>(texturePath),
            Margins = Vector2I.One * GutterTexels,
            Separation = Vector2I.One * GutterTexels * 2,
            TextureRegionSize = Vector2I.One * CellTexels,
            UseTexturePadding = false
        };
    }

    public static TileMapLayer CreateLayer(TileSet tileSet)
    {
        return new TileMapLayer { TileSet = tileSet, Scale = Vector2.One / TexelsPerUnit };
    }

    public static void BlockCell(TileData tileData)
    {
        const float halfSize = CellTexels / 2f;
        tileData.AddCollisionPolygon(0);
        tileData.SetCollisionPolygonPoints(0, 0,
        [
            new Vector2(-halfSize, -halfSize), new Vector2(halfSize, -halfSize),
            new Vector2(halfSize, halfSize), new Vector2(-halfSize, halfSize)
        ]);
    }
}
