using Godot;

namespace ArpgBase.Interface;

[GlobalClass]
public partial class PortalRing : Control
{
    private const int SegmentCount = 80;
    private const float SweepDegrees = 268f;
    private const float GapShare = 0.28f;
    private const float ThicknessShare = 0.034f;
    private const int PointsPerSegment = 4;
    private const float ChaseSpeed = 5f;

    private static readonly Color LitColor = new(1f, 0.81f, 0.53f);
    private static readonly Color GlowColor = new(1f, 0.35f, 0.08f, 0.16f);
    private static readonly Color TrackColor = new(0.66f, 0.56f, 0.49f, 0.2f);
    private static readonly float[] GlowWidths = [2f, 3.4f];

    private PortalBackdrop _backdrop = null!;
    private float _shownProgress;
    private int _shownSegments;

    [Export] public float Progress { get; set; } = 1f;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _backdrop = GetParent<PortalBackdrop>();
        _shownProgress = Progress;
        _shownSegments = CountLitSegments();
        Resized += QueueRedraw;
    }

    public override void _Process(double delta)
    {
        _shownProgress = Mathf.Lerp(_shownProgress, Progress, 1f - Mathf.Exp(-ChaseSpeed * (float)delta));
        var litSegments = CountLitSegments();
        if (litSegments == _shownSegments)
        {
            return;
        }

        _shownSegments = litSegments;
        QueueRedraw();
    }

    public override void _Draw()
    {
        for (var segment = 0; segment < SegmentCount; segment++)
        {
            DrawSegment(segment, segment < _shownSegments);
        }
    }

    private int CountLitSegments() => Mathf.RoundToInt(SegmentCount * Mathf.Clamp(_shownProgress, 0f, 1f));

    private void DrawSegment(int segment, bool isLit)
    {
        const float segmentDegrees = SweepDegrees / SegmentCount;
        var startDegrees = segment * segmentDegrees - SweepDegrees / 2f - 90f;
        var start = Mathf.DegToRad(startDegrees);
        var end = Mathf.DegToRad(startDegrees + segmentDegrees * (1f - GapShare));
        var thickness = _backdrop.RingRadius * ThicknessShare;
        if (!isLit)
        {
            DrawSegmentArc(start, end, TrackColor, thickness);
            return;
        }

        foreach (var glowWidth in GlowWidths)
        {
            DrawSegmentArc(start, end, GlowColor, thickness * glowWidth);
        }

        DrawSegmentArc(start, end, LitColor, thickness);
    }

    private void DrawSegmentArc(float start, float end, Color color, float width)
    {
        DrawArc(_backdrop.RingCenter, _backdrop.RingRadius, start, end, PointsPerSegment, color, width, true);
    }
}
