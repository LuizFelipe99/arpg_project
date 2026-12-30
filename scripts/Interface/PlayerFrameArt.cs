using Godot;

namespace ArpgBase.Interface;

public partial class PlayerFrameArt : Control
{
    private static readonly Color Outline = new("040a12");
    private static readonly Color Metal = new("2a4358");
    private static readonly Color MetalLight = new("5f8aa8");
    private static readonly Color MetalDark = new("142433");
    private static readonly Color Hollow = new("07111c");
    private static readonly BarPalette HealthPalette =
        new(new Color("2e0b0e"), new Color("b8262b"), new Color("e0524a"), new Color("7a1419"));
    private static readonly BarPalette ManaPalette =
        new(new Color("0b1430"), new Color("2c5cc4"), new Color("5b8ff0"), new Color("1a3a85"));
    private static readonly BarPalette ExperiencePalette =
        new(new Color("1c1608"), new Color("d6a63c"), new Color("e8c464"), new Color("a07a24"));
    private static readonly Color ShieldFace = new("123a56");
    private static readonly Color ShieldLight = new("3a86b0");
    private static readonly Color ParagonFace = new("2d1846");
    private static readonly Color ParagonLight = new("6a45a0");

    private PlayerFrameLayout _layout = null!;
    private float _healthRatio;
    private float _manaRatio;
    private float _experienceRatio;
    private bool _showsParagon;

    public void Initialize(PlayerFrameLayout layout)
    {
        _layout = layout;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Display(float healthRatio, float manaRatio, float experienceRatio, bool showsParagon)
    {
        var changed = !Mathf.IsEqualApprox(_healthRatio, healthRatio)
            || !Mathf.IsEqualApprox(_manaRatio, manaRatio)
            || !Mathf.IsEqualApprox(_experienceRatio, experienceRatio)
            || _showsParagon != showsParagon;
        _healthRatio = healthRatio;
        _manaRatio = manaRatio;
        _experienceRatio = experienceRatio;
        _showsParagon = showsParagon;
        if (changed)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        DrawBarPlate();
        DrawBar(_layout.HealthTop, _layout.HealthHeight, _healthRatio, HealthPalette);
        DrawBar(_layout.ManaTop, _layout.ManaHeight, _manaRatio, ManaPalette);
        DrawBar(_layout.ExperienceTop, _layout.ExperienceHeight, _experienceRatio, ExperiencePalette);
        DrawPortraitFrame();
        DrawShield(_layout.LevelBadgeLeft, _layout.LevelBadgeTop, _layout.LevelBadgeWidth, _layout.LevelBadgeHeight);
        if (_showsParagon)
        {
            DrawDiamond(_layout.ParagonBadgeLeft, _layout.ParagonBadgeTop, _layout.ParagonBadgeSize);
        }
    }

    private void DrawBarPlate()
    {
        var left = _layout.BarsLeft - 2;
        var top = _layout.HealthTop - 2;
        var width = _layout.BarWidth + 4;
        var height = _layout.ExperienceTop + _layout.ExperienceHeight + 2 - top;
        Pixel(left - 1, top, width + 1, height, Outline);
        Pixel(left, top + 1, width - 1, height - 2, MetalDark);
        Pixel(left, top + 1, width - 1, 1, Metal);
        var tipTop = top + height / 2 - 2;
        Pixel(left + width, tipTop, 1, 4, Outline);
        Pixel(left + width + 1, tipTop + 1, 1, 2, Outline);
    }

    private void DrawBar(int top, int height, float ratio, BarPalette palette)
    {
        var left = _layout.BarsLeft;
        var width = _layout.BarWidth;
        Pixel(left, top, width, height, Outline);
        Pixel(left + 1, top + 1, width - 2, height - 2, palette.Trough);
        var filled = Mathf.RoundToInt((width - 2) * Mathf.Clamp(ratio, 0f, 1f));
        if (filled <= 0)
        {
            return;
        }

        Pixel(left + 1, top + 1, filled, height - 2, palette.Fill);
        if (height < 5)
        {
            return;
        }

        Pixel(left + 1, top + 1, filled, 1, palette.Light);
        Pixel(left + 1, top + height - 2, filled, 1, palette.Shade);
    }

    private void DrawPortraitFrame()
    {
        var size = _layout.PortraitSize;
        DrawCornerSpikes(size);
        Pixel(0, 0, size, size, Outline);
        Pixel(1, 1, size - 2, size - 2, Metal);
        Pixel(1, 1, size - 2, 1, MetalLight);
        Pixel(1, 1, 1, size - 2, MetalLight);
        Pixel(1, size - 2, size - 2, 1, MetalDark);
        Pixel(size - 2, 1, 1, size - 2, MetalDark);
        var inset = _layout.PortraitInset;
        Pixel(inset - 1, inset - 1, size - inset * 2 + 2, size - inset * 2 + 2, Outline);
        Pixel(inset, inset, size - inset * 2, size - inset * 2, Hollow);
    }

    private void DrawCornerSpikes(int size)
    {
        (float X, float Y, float StepX, float StepY)[] corners =
            [(0f, 0f, -1f, -1f), (size, 0f, 1f, -1f), (0f, size, -1f, 1f), (size, size, 1f, 1f)];
        foreach (var (x, y, stepX, stepY) in corners)
        {
            var tip = new Vector2(x + stepX * 3.2f, y + stepY * 3.2f);
            Shape(Outline, new Vector2(x - stepX * 3f, y), tip, new Vector2(x, y - stepY * 3f));
            Shape(MetalLight, new Vector2(x - stepX * 0.6f, y + stepY * 0.6f), tip, new Vector2(x + stepX * 0.6f, y - stepY * 0.6f));
        }

        var middle = size / 2f;
        Shape(Outline, new Vector2(middle - 3f, 0f), new Vector2(middle, -3f), new Vector2(middle + 3f, 0f));
        Shape(MetalLight, new Vector2(middle - 1.2f, -1f), new Vector2(middle, -2.4f), new Vector2(middle + 1.2f, -1f));
        Shape(Outline, new Vector2(0f, middle - 3f), new Vector2(-3f, middle), new Vector2(0f, middle + 3f));
        Shape(MetalLight, new Vector2(-1f, middle - 1.2f), new Vector2(-2.4f, middle), new Vector2(-1f, middle + 1.2f));
    }

    private void DrawShield(int left, int top, int width, int height)
    {
        DrawShieldBody(left, top, width, height, Outline);
        DrawShieldBody(left + 1, top + 1, width - 2, height - 2, MetalLight);
        DrawShieldBody(left + 2, top + 2, width - 4, height - 4, ShieldFace);
        Pixel(left + 2, top + 2, width - 4, 1, ShieldLight);
    }

    private void DrawShieldBody(int left, int top, int width, int height, Color color)
    {
        var shoulder = top + height - width / 2f;
        Shape(
            color,
            new Vector2(left, top),
            new Vector2(left + width, top),
            new Vector2(left + width, shoulder),
            new Vector2(left + width / 2f, top + height),
            new Vector2(left, shoulder));
    }

    private void DrawDiamond(int left, int top, int size)
    {
        DrawDiamondBody(left, top, size, Outline);
        DrawDiamondBody(left + 1, top + 1, size - 2, ParagonLight);
        DrawDiamondBody(left + 2, top + 2, size - 4, ParagonFace);
    }

    private void DrawDiamondBody(int left, int top, int size, Color color)
    {
        var half = size / 2f;
        Shape(
            color,
            new Vector2(left + half, top),
            new Vector2(left + size, top + half),
            new Vector2(left + half, top + size),
            new Vector2(left, top + half));
    }

    private void Shape(Color color, params Vector2[] gridPoints)
    {
        var points = gridPoints.Select(_layout.ToScreen).ToArray();
        DrawColoredPolygon(points, color);
        DrawPolyline([.. points, points[0]], color, 1f, true);
    }

    private void Pixel(int left, int top, int width, int height, Color color)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        DrawRect(_layout.ToScreen(left, top, width, height), color);
    }
}
