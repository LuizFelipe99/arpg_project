using Godot;

namespace ArpgBase.World;

public sealed class LiquidPainter(ZoneLayout layout, LiquidFeature liquid, Random random)
{
    public const uint LiquidPhysicsLayer = 16;

    private const int EdgeCombinationCount = 16;
    private const int VariantCount = 3;
    private const int GlowSpacing = 7;
    private const int MaximumGlowCount = 48;
    private const float GlowEnergy = 0.7f;
    private const float GlowTextureScale = 2.2f;
    private const int GlowTextureSize = 256;

    private static readonly Vector2I[] EdgeOffsets = [Vector2I.Up, Vector2I.Right, Vector2I.Down, Vector2I.Left];

    public void Paint(Node2D ground)
    {
        if (layout.LiquidCells.Count == 0)
        {
            return;
        }

        ground.AddChild(CreateLiquidLayer());
        foreach (var glow in CreateGlows())
        {
            ground.AddChild(glow);
        }
    }

    private TileMapLayer CreateLiquidLayer()
    {
        var liquidLayer = new TileMapLayer
        {
            TileSet = CreateTileSet(),
            Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded }
        };
        foreach (var cell in layout.LiquidCells)
        {
            liquidLayer.SetCell(cell, 0, new Vector2I(CombineEdges(cell), random.Next(VariantCount)));
        }

        return liquidLayer;
    }

    private TileSet CreateTileSet()
    {
        var cellSize = Vector2I.One * ZoneLayout.CellSize;
        var source = new TileSetAtlasSource
        {
            Texture = GD.Load<Texture2D>(liquid.TexturePath),
            TextureRegionSize = cellSize
        };
        var tileSet = new TileSet { TileSize = cellSize };
        tileSet.AddPhysicsLayer();
        tileSet.SetPhysicsLayerCollisionLayer(0, LiquidPhysicsLayer);
        tileSet.SetPhysicsLayerCollisionMask(0, 0);
        tileSet.AddSource(source, 0);
        for (var variant = 0; variant < VariantCount; variant++)
        {
            for (var edges = 0; edges < EdgeCombinationCount; edges++)
            {
                var atlasCoordinates = new Vector2I(edges, variant);
                source.CreateTile(atlasCoordinates);
                AddCollision(source.GetTileData(atlasCoordinates, 0));
            }
        }

        return tileSet;
    }

    private static void AddCollision(TileData tileData)
    {
        const float halfSize = ZoneLayout.CellSize / 2f;
        tileData.AddCollisionPolygon(0);
        tileData.SetCollisionPolygonPoints(0, 0,
        [
            new Vector2(-halfSize, -halfSize), new Vector2(halfSize, -halfSize),
            new Vector2(halfSize, halfSize), new Vector2(-halfSize, halfSize)
        ]);
    }

    private int CombineEdges(Vector2I cell)
    {
        return Enumerable.Range(0, EdgeOffsets.Length)
            .Where(edgeIndex => !layout.IsLiquid(cell + EdgeOffsets[edgeIndex]))
            .Sum(edgeIndex => 1 << edgeIndex);
    }

    private IEnumerable<PointLight2D> CreateGlows()
    {
        var texture = CreateGlowTexture();
        var color = Color.FromHtml(liquid.GlowColor);
        return layout.LiquidCells
            .GroupBy(cell => new Vector2I(cell.X / GlowSpacing, cell.Y / GlowSpacing))
            .Select(group => group.OrderBy(cell => cell.X + cell.Y).ElementAt(group.Count() / 2))
            .Take(MaximumGlowCount)
            .Select(cell => new PointLight2D
            {
                Position = ZoneLayout.ToPosition(cell),
                Texture = texture,
                TextureScale = GlowTextureScale,
                Color = color,
                Energy = GlowEnergy
            });
    }

    private static GradientTexture2D CreateGlowTexture()
    {
        var gradient = new Gradient
        {
            Offsets = [0f, 0.45f, 1f],
            Colors = [new Color(1f, 1f, 1f), new Color(0.3f, 0.3f, 0.3f), new Color(0f, 0f, 0f)]
        };
        return new GradientTexture2D
        {
            Gradient = gradient,
            Width = GlowTextureSize,
            Height = GlowTextureSize,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1f, 0.5f)
        };
    }
}
