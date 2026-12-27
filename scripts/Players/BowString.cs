using ArpgBase.Combat;
using ArpgBase.Players.Motions;
using Godot;

namespace ArpgBase.Players;

public partial class BowString : Node2D
{
    private const float OutlineWidth = 4.4f;
    private const float StringWidth = 1.8f;
    private const float ArrowOverhang = 24f;
    private const float ArrowLength = 36f;
    private const float ArrowTailRatio = 0.5f;
    private const float NockedHold = 0.5f;

    private static readonly Color Outline = new(0.12f, 0.07f, 0.06f);
    private static readonly Color Thread = new(0.93f, 0.9f, 0.82f);

    private HeroGrip? _grip;
    private Vector2 _nock;
    private bool _hasArrow;

    public void Wear(HeroGrip? grip)
    {
        _grip = grip?.String is null ? null : grip;
        Visible = _grip is not null;
    }

    public void Pull(Vector2 heldPoint, float hold)
    {
        if (_grip?.String is not { } bowString)
        {
            return;
        }

        _nock = bowString.RestPoint.Lerp(heldPoint, hold);
        _hasArrow = hold > NockedHold;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_grip?.String is not { } bowString)
        {
            return;
        }

        Vector2[] points = [bowString.TopTip, _nock, bowString.BottomTip];
        DrawPolyline(points, Outline, OutlineWidth, true);
        DrawPolyline(points, Thread, StringWidth, true);
        if (_hasArrow)
        {
            DrawArrow(_grip.Point + Vector2.Right * ArrowOverhang);
        }
    }

    private void DrawArrow(Vector2 tip)
    {
        var shaft = tip - _nock;
        var scale = shaft.Length() / ArrowLength;
        DrawSetTransform(_nock + shaft * ArrowTailRatio, shaft.Angle());
        ArrowPainter.Paint(this, scale, default, false);
        DrawSetTransform(Vector2.Zero);
    }
}
