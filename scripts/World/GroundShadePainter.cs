using Godot;

namespace ArpgBase.World;

public sealed class GroundShadePainter(ZoneLayout layout, Rect2I area, Color ambientColor)
{
    private const string ShaderPath = "res://assets/shaders/ground_shade.gdshader";
    private const int TexelSize = 4;
    private const int TexelsPerCell = ZoneLayout.CellSize / TexelSize;
    private const int StainSamplesPerCell = 2;
    private const int StainSeed = 7;
    private const float StainFrequency = 0.045f;
    private const float WallShade = 0.55f;
    private const float WallReach = 0.4f;
    private const float StainShade = 0.3f;
    private const float CastShade = 0.62f;
    private const float CastFade = 0.45f;
    private const float ShadeColorDarkening = 0.72f;

    private static readonly Vector2 CastDirection = new(0.62f, -0.34f);

    private static readonly Vector2I[] SurroundingOffsets =
        ZoneLayout.EnumerateCells(new Rect2I(-1, -1, 3, 3)).Where(offset => offset != Vector2I.Zero).ToArray();

    private readonly Vector2I _size = area.Size * TexelsPerCell;
    private readonly Vector2 _origin = (Vector2)area.Position * ZoneLayout.CellSize;

    public Sprite2D Paint(IEnumerable<ShadowCaster> shadowCasters)
    {
        var castShades = CastShadows(shadowCasters);
        var coverage = CombineShades(castShades);
        var image = Image.CreateFromData(_size.X, _size.Y, false, Image.Format.R8, coverage);
        var material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) };
        material.SetShaderParameter("shade_color", ambientColor.Darkened(ShadeColorDarkening));
        return new Sprite2D
        {
            Texture = ImageTexture.CreateFromImage(image),
            Material = material,
            Centered = false,
            Position = _origin,
            Scale = Vector2.One * TexelSize,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear
        };
    }

    private byte[] CombineShades(float[] castShades)
    {
        var wallShades = CreateWallShades();
        var stainShades = CreateStainShades();
        var coverage = new byte[castShades.Length];
        Parallel.For(0, _size.Y, row =>
        {
            for (var column = 0; column < _size.X; column++)
            {
                var texel = row * _size.X + column;
                var litFraction = (1f - castShades[texel])
                    * (1f - WallShade * wallShades[texel] / byte.MaxValue)
                    * (1f - StainShade * Math.Max(0f, stainShades[texel] * 2f / byte.MaxValue - 1f));
                coverage[texel] = (byte)((1f - litFraction) * byte.MaxValue);
            }
        });
        ClearLiquid(coverage);
        return coverage;
    }

    private byte[] CreateWallShades()
    {
        var cellShades = new byte[area.Size.X * area.Size.Y];
        foreach (var cell in ZoneLayout.EnumerateCells(area))
        {
            var column = cell.X - area.Position.X;
            var row = cell.Y - area.Position.Y;
            cellShades[row * area.Size.X + column] = (byte)(CalculateWallShade(cell) * byte.MaxValue);
        }

        return Enlarge(Image.CreateFromData(area.Size.X, area.Size.Y, false, Image.Format.R8, cellShades));
    }

    private float CalculateWallShade(Vector2I cell)
    {
        if (IsWall(cell))
        {
            return 1f;
        }

        return WallReach * SurroundingOffsets.Count(offset => IsWall(cell + offset)) / SurroundingOffsets.Length;
    }

    private bool IsWall(Vector2I cell)
    {
        return !layout.IsWalkable(cell) && !layout.HiddenBlockedCells.Contains(cell) && !layout.IsLiquid(cell);
    }

    private byte[] CreateStainShades()
    {
        using var noise = new FastNoiseLite
        {
            Seed = StainSeed,
            Frequency = StainFrequency,
            NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex
        };
        var stains = noise.GetImage(area.Size.X * StainSamplesPerCell, area.Size.Y * StainSamplesPerCell);
        stains.Convert(Image.Format.R8);
        return Enlarge(stains);
    }

    private byte[] Enlarge(Image image)
    {
        image.Resize(_size.X, _size.Y, Image.Interpolation.Bilinear);
        return image.GetData();
    }

    private void ClearLiquid(byte[] coverage)
    {
        foreach (var cell in layout.LiquidCells)
        {
            var firstTexel = (cell - area.Position) * TexelsPerCell;
            for (var row = firstTexel.Y; row < firstTexel.Y + TexelsPerCell; row++)
            {
                Array.Clear(coverage, row * _size.X + firstTexel.X, TexelsPerCell);
            }
        }
    }

    private float[] CastShadows(IEnumerable<ShadowCaster> shadowCasters)
    {
        var castShades = new float[_size.X * _size.Y];
        foreach (var shadowCaster in shadowCasters)
        {
            CastShadow(castShades, shadowCaster);
        }

        return castShades;
    }

    private bool ReachesFloor(Vector2 topLeft, Vector2 bottomRight)
    {
        var firstCell = ZoneLayout.ToCell(topLeft + _origin);
        var lastCell = ZoneLayout.ToCell(bottomRight + _origin);
        return ZoneLayout.EnumerateCells(new Rect2I(firstCell, lastCell - firstCell + Vector2I.One))
            .Any(cell => !IsWall(cell));
    }

    private void CastShadow(float[] castShades, ShadowCaster shadowCaster)
    {
        var silhouette = shadowCaster.Silhouette;
        var foot = shadowCaster.FootPosition + Vector2.Up * silhouette.BottomPadding * shadowCaster.Scale - _origin;
        var height = silhouette.Height * shadowCaster.Scale;
        var halfWidth = silhouette.Width * shadowCaster.Scale / 2f;
        var tip = foot + CastDirection * height;
        if (!ReachesFloor(new Vector2(foot.X - halfWidth, tip.Y), new Vector2(tip.X + halfWidth, foot.Y)))
        {
            return;
        }

        var firstRow = Math.Max(0, Mathf.FloorToInt(tip.Y / TexelSize));
        var lastRow = Math.Min(_size.Y - 1, Mathf.FloorToInt(foot.Y / TexelSize));
        var firstColumn = Math.Max(0, Mathf.FloorToInt((foot.X - halfWidth) / TexelSize));
        var lastColumn = Math.Min(_size.X - 1, Mathf.CeilToInt((tip.X + halfWidth) / TexelSize));
        for (var row = firstRow; row <= lastRow; row++)
        {
            var heightAboveFoot = ((row + 0.5f) * TexelSize - foot.Y) / CastDirection.Y;
            var shade = CastShade * (1f - CastFade * Mathf.Clamp(heightAboveFoot / height, 0f, 1f));
            var bodyLeft = foot.X + heightAboveFoot * CastDirection.X - halfWidth;
            var silhouetteRow = Mathf.FloorToInt(heightAboveFoot / shadowCaster.Scale);
            for (var column = firstColumn; column <= lastColumn; column++)
            {
                var bodyOffset = (column + 0.5f) * TexelSize - bodyLeft;
                var silhouetteColumn = Mathf.FloorToInt(bodyOffset / shadowCaster.Scale);
                var sourceColumn = shadowCaster.IsMirrored ? silhouette.Width - 1 - silhouetteColumn : silhouetteColumn;
                if (!silhouette.IsSolid(sourceColumn, silhouetteRow))
                {
                    continue;
                }

                var texel = row * _size.X + column;
                castShades[texel] = Math.Max(castShades[texel], shade);
            }
        }
    }
}
