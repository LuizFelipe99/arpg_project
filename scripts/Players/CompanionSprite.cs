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
    private static readonly Color LeatherColor = Color.FromHtml("8a5a2b");
    private static readonly Color LeatherShadeColor = Color.FromHtml("6b4320");
    private static readonly Color LeatherLightColor = Color.FromHtml("b07a42");
    private static readonly Color StringColor = Color.FromHtml("e3b65a");
    private static readonly Color WingColor = Color.FromHtml("f2e6cc");
    private static readonly Color WingEdgeColor = Color.FromHtml("c9b48c");
    private static readonly Color EyeColor = Color.FromHtml("fdfaf2");
    private static readonly Color PupilColor = Color.FromHtml("2a1a10");
    private static readonly Vector2[] WingShape =
        [new(0f, 0f), new(-9f, -9f), new(-15f, -7f), new(-13f, -1f), new(-7f, 3f)];

    private float _elapsedSeconds;
    private float _facing = 1f;
    private Texture2D? _carriedIcon;
    private float _carryRemainingSeconds;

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
        DrawColoredPolygon(points, WingColor);
        DrawPolyline([.. points, points[0]], WingEdgeColor, 1f);
    }

    private void DrawPouch()
    {
        DrawColoredPolygon(
            [new Vector2(-6f, -5f), new Vector2(6f, -5f), new Vector2(4f, -11f), new Vector2(-4f, -11f)],
            LeatherColor);
        FillOval(new Vector2(0f, -12f), new Vector2(6f, 2.5f), LeatherLightColor);
        FillOval(new Vector2(0f, 2f), new Vector2(11f, 9.5f), LeatherColor);
        FillOval(new Vector2(0f, 6f), new Vector2(9f, 5f), LeatherShadeColor);
        FillOval(new Vector2(-5f, -1f), new Vector2(2.5f, 3.5f), LeatherLightColor);
        DrawLine(new Vector2(-6f, -6f), new Vector2(6f, -6f), StringColor, 2f);
        DrawCircle(new Vector2(3f, -6f), 2f, StringColor);
        DrawLine(new Vector2(3f, -6f), new Vector2(6f, -1f), StringColor, 1f);
        DrawCircle(new Vector2(0f, 6f), 2.5f, StringColor);
        DrawArc(new Vector2(0f, 6f), 2.5f, 0f, Mathf.Tau, 12, LeatherShadeColor, 0.8f);
    }

    private void DrawFace()
    {
        foreach (var eyeX in new[] { -2f, 4.5f })
        {
            DrawCircle(new Vector2(eyeX, 0f), 2.6f, EyeColor);
            DrawCircle(new Vector2(eyeX + 0.9f, 0.3f), 1.3f, PupilColor);
        }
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
