using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class StormOrbPainter : OrbPainter
{
    private const int ArcCount = 5;
    private const int ArcSteps = 9;
    private const float CoreRadius = 22f;

    protected override void PaintOrb(CanvasItem canvas, EffectMoment moment)
    {
        PaintSphere(canvas, CoreRadius, moment.Palette);
        for (var arcIndex = 0; arcIndex < ArcCount; arcIndex++)
        {
            PaintArc(canvas, moment, arcIndex);
        }
    }

    private static void PaintArc(CanvasItem canvas, EffectMoment moment, int arcIndex)
    {
        var turn = arcIndex % 2 == 0 ? 1.5f : -1.1f;
        var startAngle = moment.ElapsedSeconds * turn + arcIndex * 1.4f;
        var points = new Vector2[ArcSteps];
        for (var stepIndex = 0; stepIndex < ArcSteps; stepIndex++)
        {
            var wave = Mathf.Sin(stepIndex * 2.1f + moment.ElapsedSeconds * 7f + arcIndex) * 5f;
            points[stepIndex] = Vector2.FromAngle(startAngle + stepIndex * 0.17f) * (CoreRadius + 13f + arcIndex * 2.5f + wave);
        }

        canvas.DrawPolyline(points, new Color(moment.Palette.Main, 0.3f), 6f);
        canvas.DrawPolyline(points, new Color(moment.Palette.Core, 0.75f), 1.8f);
    }
}
