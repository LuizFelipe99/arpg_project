using Godot;

namespace ArpgBase.Players;

public partial class CompanionSprite : Node2D
{
    private const float HoverHeight = 30f;
    private const float BobAmplitude = 3f;
    private const float BobSpeed = 3f;
    private const float FlapSpeed = 12f;
    private const float FlapAngle = 0.35f;
    private const float TurnSpeed = 30f;
    private const float CarriedIconSize = 16f;
    private const int OvalSegments = 20;

    private static readonly Color ShadowColor = new(0f, 0f, 0f, 0.28f);
    private static readonly Color EyeColor = Color.FromHtml("fdfaf2");
    private static readonly Color PupilColor = Color.FromHtml("2a1a10");
    private static readonly Vector2[] WingShape =
        [new(0f, 0f), new(-9f, -9f), new(-15f, -7f), new(-13f, -1f), new(-7f, 3f)];

    private Color _bodyColor;
    private Color _shadeColor;
    private Color _lightColor;
    private Color _trimColor;
    private Color _wingColor;
    private Color _wingEdgeColor;
    private CompanionAccessory _accessory;
    private float _elapsedSeconds;
    private float _facing = 1f;
    private Texture2D? _carriedIcon;
    private float _carryRemainingSeconds;

    public void Wear(CompanionOutfit outfit)
    {
        _bodyColor = Color.FromHtml(outfit.BodyHex);
        _shadeColor = Color.FromHtml(outfit.ShadeHex);
        _lightColor = Color.FromHtml(outfit.LightHex);
        _trimColor = Color.FromHtml(outfit.TrimHex);
        _wingColor = Color.FromHtml(outfit.WingHex);
        _wingEdgeColor = Color.FromHtml(outfit.WingEdgeHex);
        _accessory = outfit.Accessory;
        QueueRedraw();
    }

    public void Advance(Vector2 movement, float deltaSeconds)
    {
        _elapsedSeconds += deltaSeconds;
        _carryRemainingSeconds = Mathf.Max(0f, _carryRemainingSeconds - deltaSeconds);
        if (deltaSeconds > 0f && Mathf.Abs(movement.X / deltaSeconds) > TurnSpeed)
        {
            _facing = Mathf.Sign(movement.X);
        }

        QueueRedraw();
    }

    public void Carry(Texture2D? icon, float minimumSeconds)
    {
        _carriedIcon = icon;
        _carryRemainingSeconds = minimumSeconds;
    }

    public void Deliver()
    {
        if (_carryRemainingSeconds > 0f)
        {
            return;
        }

        _carriedIcon = null;
    }

    public override void _Draw()
    {
        FillOval(Vector2.Zero, new Vector2(10f, 4f), ShadowColor);
        var bodyCenter = new Vector2(0f, -HoverHeight + Mathf.Sin(_elapsedSeconds * BobSpeed) * BobAmplitude);
        DrawSetTransform(bodyCenter, 0f, new Vector2(_facing, 1f));
        DrawWings();
        DrawPouch();
        DrawFace();
        DrawAccessory();
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        DrawCarriedIcon(bodyCenter);
    }

    private void DrawWings()
    {
        var flap = Mathf.Sin(_elapsedSeconds * FlapSpeed) * FlapAngle;
        DrawWing(new Vector2(-8f, -1f), flap, 1f);
        DrawWing(new Vector2(8f, -1f), flap, -1f);
    }

    private void DrawWing(Vector2 shoulder, float flap, float side)
    {
        var points = WingShape
            .Select(point => shoulder + new Vector2(point.X * side, point.Y).Rotated(-flap * side))
            .ToArray();
        DrawColoredPolygon(points, _wingColor);
        DrawPolyline([.. points, points[0]], _wingEdgeColor, 1f);
    }

    private void DrawPouch()
    {
        DrawColoredPolygon(
            [new Vector2(-6f, -5f), new Vector2(6f, -5f), new Vector2(4f, -11f), new Vector2(-4f, -11f)],
            _bodyColor);
        FillOval(new Vector2(0f, -12f), new Vector2(6f, 2.5f), _lightColor);
        FillOval(new Vector2(0f, 2f), new Vector2(11f, 9.5f), _bodyColor);
        FillOval(new Vector2(0f, 6f), new Vector2(9f, 5f), _shadeColor);
        FillOval(new Vector2(-5f, -1f), new Vector2(2.5f, 3.5f), _lightColor);
        DrawLine(new Vector2(-6f, -6f), new Vector2(6f, -6f), _trimColor, 2f);
        DrawCircle(new Vector2(3f, -6f), 2f, _trimColor);
        DrawLine(new Vector2(3f, -6f), new Vector2(6f, -1f), _trimColor, 1f);
        DrawCircle(new Vector2(0f, 6f), 2.5f, _trimColor);
        DrawArc(new Vector2(0f, 6f), 2.5f, 0f, Mathf.Tau, 12, _shadeColor, 0.8f);
    }

    private void DrawFace()
    {
        foreach (var eyeX in new[] { -2f, 4.5f })
        {
            DrawCircle(new Vector2(eyeX, 0f), 2.6f, EyeColor);
            DrawCircle(new Vector2(eyeX + 0.9f, 0.3f), 1.3f, PupilColor);
        }
    }

    private void DrawAccessory()
    {
        switch (_accessory)
        {
            case CompanionAccessory.Leaf:
                DrawLeaf();
                break;
            case CompanionAccessory.SailorHat:
                DrawSailorHat();
                break;
            case CompanionAccessory.Scarf:
                DrawScarf();
                break;
            case CompanionAccessory.Flame:
                DrawFlame();
                break;
            case CompanionAccessory.Moon:
                DrawMoon();
                break;
            case CompanionAccessory.Horns:
                DrawHorn(-1f);
                DrawHorn(1f);
                break;
            case CompanionAccessory.Crown:
                DrawCrown();
                break;
        }
    }

    private void DrawLeaf()
    {
        DrawLine(new Vector2(0f, -13f), new Vector2(1f, -18f), _shadeColor, 1.5f);
        DrawColoredPolygon([new(1f, -17f), new(4f, -23f), new(11f, -23f), new(8f, -17f)], _lightColor);
        DrawLine(new Vector2(1f, -17f), new Vector2(9f, -22f), _shadeColor, 1f);
    }

    private void DrawSailorHat()
    {
        FillOval(new Vector2(0f, -17f), new Vector2(7f, 4f), _wingColor);
        DrawLine(new Vector2(-8f, -14f), new Vector2(8f, -14f), _shadeColor, 3f);
        DrawCircle(new Vector2(0f, -20.5f), 1.6f, _trimColor);
    }

    private void DrawScarf()
    {
        DrawLine(new Vector2(-7f, -7f), new Vector2(7f, -7f), _trimColor, 4f);
        DrawColoredPolygon([new(-6f, -6f), new(-2f, -6f), new(-4f, 5f), new(-8f, 4f)], _trimColor);
        DrawLine(new Vector2(-7.5f, 2f), new Vector2(-3.5f, 2.6f), _wingColor, 1f);
    }

    private void DrawFlame()
    {
        var sway = Mathf.Sin(_elapsedSeconds * BobSpeed) * 1.5f;
        DrawColoredPolygon([new(-4.5f, -12f), new(-3f, -18f), new(sway, -24f), new(3f, -18f), new(4.5f, -12f)], _trimColor);
        DrawColoredPolygon([new(-2f, -12f), new(sway * 0.5f, -18f), new(2f, -12f)], _wingColor);
    }

    private void DrawMoon()
    {
        var points = new List<Vector2>();
        for (var step = 0; step <= 10; step++)
        {
            points.Add(new Vector2(0f, -20f) + Vector2.FromAngle(Mathf.Lerp(0.9f, Mathf.Tau - 0.9f, step / 10f)) * 6f);
        }

        for (var step = 1; step < 10; step++)
        {
            points.Add(new Vector2(2.5f, -20f) + Vector2.FromAngle(Mathf.Lerp(Mathf.Tau - 1.25f, 1.25f, step / 10f)) * 4.8f);
        }

        DrawColoredPolygon([.. points], _trimColor);
    }

    private void DrawHorn(float side)
    {
        DrawColoredPolygon([new(3f * side, -12f), new(7f * side, -11f), new(9f * side, -19f)], _trimColor);
    }

    private void DrawCrown()
    {
        DrawColoredPolygon(
            [new(-6f, -13f), new(-7f, -20f), new(-3f, -17f), new(0f, -22f), new(3f, -17f), new(7f, -20f), new(6f, -13f)],
            _trimColor);
        DrawCircle(new Vector2(0f, -15.5f), 1.4f, _bodyColor);
    }

    private void DrawCarriedIcon(Vector2 bodyCenter)
    {
        if (_carriedIcon is null)
        {
            return;
        }

        var topLeft = bodyCenter + new Vector2(-CarriedIconSize / 2f, -16f - CarriedIconSize);
        DrawTextureRect(_carriedIcon, new Rect2(topLeft, new Vector2(CarriedIconSize, CarriedIconSize)), false);
    }

    private void FillOval(Vector2 center, Vector2 radius, Color color)
    {
        var points = Enumerable.Range(0, OvalSegments)
            .Select(index => center + Vector2.FromAngle(Mathf.Tau * index / OvalSegments) * radius)
            .ToArray();
        DrawColoredPolygon(points, color);
    }
}
