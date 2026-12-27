using Godot;

namespace ArpgBase.World;

public sealed class TerrainPainter(ZoneLayout layout, Rect2I area)
{
    private const string TerrainShaderPath = "res://assets/shaders/terrain.gdshader";
    private const string LiquidShaderPath = "res://assets/shaders/liquid.gdshader";
    private const string LiquidMaterial = "liquid";
    private const string BorderNoise = "border_noise";
    private const int AccentCount = 2;

    private readonly ImageTexture _cellMap = CreateCellMap(layout, area);

    public Sprite2D PaintGround(TerrainDefinition terrain)
    {
        var material = CreateMaterial(TerrainShaderPath);
        ApplySurface(material, "floor", terrain.Floor);
        ApplySurface(material, "wild", terrain.Wild);
        ApplySurface(material, "cliff", terrain.Cliff);
        ApplySurface(material, "paved", terrain.Paved);
        return CreateSprite(material);
    }

    public Sprite2D PaintLiquid(LiquidFeature liquid, TerrainDefinition terrain)
    {
        var material = CreateMaterial(LiquidShaderPath);
        material.SetShaderParameter("liquid_tones", LoadMaterial(LiquidMaterial));
        material.SetShaderParameter("liquid_colors", liquid.Colors.Select(color => Color.FromHtml(color)).ToArray());
        material.SetShaderParameter("crust_color", Color.FromHtml(terrain.Cliff.DarkColor));
        return CreateSprite(material);
    }

    private static ImageTexture CreateCellMap(ZoneLayout layout, Rect2I area)
    {
        var image = Image.CreateEmpty(area.Size.X, area.Size.Y, false, Image.Format.Rgb8);
        foreach (var cell in ZoneLayout.EnumerateCells(area))
        {
            image.SetPixelv(cell - area.Position, ClassifyCell(layout, cell));
        }

        return ImageTexture.CreateFromImage(image);
    }

    private static Color ClassifyCell(ZoneLayout layout, Vector2I cell)
    {
        if (layout.IsLiquid(cell))
        {
            return Colors.Blue;
        }

        if (layout.PavedCells.Contains(cell))
        {
            return Colors.Lime;
        }

        return layout.IsWild(cell) ? Colors.Red : Colors.Black;
    }

    private ShaderMaterial CreateMaterial(string shaderPath)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>(shaderPath) };
        material.SetShaderParameter("area_origin", (Vector2)area.Position * ZoneLayout.CellSize);
        material.SetShaderParameter("area_size", (Vector2)area.Size * ZoneLayout.CellSize);
        material.SetShaderParameter(BorderNoise, LoadMaterial(BorderNoise));
        return material;
    }

    private static void ApplySurface(ShaderMaterial material, string layer, TerrainSurface surface)
    {
        material.SetShaderParameter($"{layer}_tones", LoadMaterial(surface.Material));
        material.SetShaderParameter($"{layer}_colors", FindColors(surface));
    }

    private static Color[] FindColors(TerrainSurface surface)
    {
        string[] tones = [surface.DarkColor, surface.BaseColor, surface.LightColor];
        var accents = surface.AccentColors?.Select(color => Color.FromHtml(color)) ?? Enumerable.Repeat(Colors.Transparent, AccentCount);
        return [.. tones.Select(color => Color.FromHtml(color)), .. accents];
    }

    private static Texture2D LoadMaterial(string material)
    {
        return GD.Load<Texture2D>($"res://assets/terrain/{material}.png");
    }

    private Sprite2D CreateSprite(ShaderMaterial material)
    {
        return new Sprite2D
        {
            Texture = _cellMap,
            Material = material,
            Centered = false,
            Position = (Vector2)area.Position * ZoneLayout.CellSize,
            Scale = Vector2.One * ZoneLayout.CellSize,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear
        };
    }
}
