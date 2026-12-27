using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class ShieldPushPainter : IEffectPainter
{
    private const int WaveCount = 3;
    private const int ArcSteps = 14;
    private const float HalfAngle = 0.6f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var push = EffectMoment.EaseOut(moment.Progress * 1.7f);
        var direction = Vector2.FromAngle(moment.Angle);
        for (var waveIndex = 0; waveIndex < WaveCount; waveIndex++)
        {
            var radius = moment.Radius * push * (1f - 0.17f * waveIndex);
            var opacity = 0.6f - 0.17f * waveIndex;
            canvas.DrawArc(
                Vector2.Zero, radius, moment.Angle - HalfAngle, moment.Angle + HalfAngle, ArcSteps,
                new Color(moment.Palette.Main, opacity * 0.6f), 11f - 2f * waveIndex, true);
            canvas.DrawArc(
                Vector2.Zero, radius, moment.Angle - HalfAngle * 0.8f, moment.Angle + HalfAngle * 0.8f, ArcSteps,
                new Color(moment.Palette.Core, opacity), 3.5f, true);
        }

        moment.Place(canvas, direction * moment.Radius * 0.62f * push, 0f, 1.35f);
        ShapePainter.PaintShield(canvas);
        moment.Release(canvas);
    }
}
