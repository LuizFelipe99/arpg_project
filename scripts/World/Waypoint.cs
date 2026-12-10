using Godot;

namespace ArpgBase.World;

public partial class Waypoint : Interactable
{
    private const float PlatformRadius = 46f;
    private const int RuneCount = 6;

    private static readonly Color StoneColor = new(0.36f, 0.36f, 0.44f);
    private static readonly Color DormantColor = new(0.5f, 0.5f, 0.56f);
    private static readonly Color ActiveColor = new(0.35f, 0.8f, 1f);

    private bool _isActive;

    public void SetActive(bool isActive)
    {
        _isActive = isActive;
        GetNode<PointLight2D>("Light").Enabled = isActive;
    }

    public override void _Draw()
    {
        var runeColor = _isActive ? ActiveColor : DormantColor;
        DrawSetTransform(Vector2.Zero, 0f, new Vector2(1f, 0.62f));
        DrawCircle(new Vector2(0f, 10f), PlatformRadius, StoneColor.Darkened(0.45f));
        DrawCircle(Vector2.Zero, PlatformRadius, StoneColor);
        DrawArc(Vector2.Zero, PlatformRadius - 6f, 0f, Mathf.Tau, 40, runeColor, 3f);
        DrawArc(Vector2.Zero, PlatformRadius * 0.45f, 0f, Mathf.Tau, 28, runeColor, 3f);
        for (var runeIndex = 0; runeIndex < RuneCount; runeIndex++)
        {
            var direction = Vector2.FromAngle(Mathf.Tau * runeIndex / RuneCount + ElapsedSeconds * 0.3f);
            DrawLine(direction * PlatformRadius * 0.5f, direction * PlatformRadius * 0.8f, runeColor, 4f);
        }

        if (!_isActive)
        {
            return;
        }

        DrawSetTransform(Vector2.Zero);
        var pulse = 0.28f + 0.08f * Mathf.Sin(ElapsedSeconds * 3f);
        var baseColor = new Color(ActiveColor, pulse);
        var topColor = new Color(ActiveColor, 0f);
        DrawPolygon(
            [new Vector2(-24f, 4f), new Vector2(24f, 4f), new Vector2(32f, -90f), new Vector2(-32f, -90f)],
            [baseColor, baseColor, topColor, topColor]);
    }
}
