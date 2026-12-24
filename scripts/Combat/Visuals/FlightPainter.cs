using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class FlightPainter(IEffectPainter missile, float missileRadius) : IEffectPainter
{
    private const float FlightShare = 0.5f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var flight = EffectMoment.EaseOut(moment.Progress / FlightShare);
        var direction = Vector2.FromAngle(moment.Angle);
        var head = direction * moment.Radius * flight;
        var tail = direction * moment.Radius * Mathf.Clamp(moment.Progress * 1.3f - 0.3f, 0f, 1f);
        SoftMeshes.DrawStreak(canvas, tail, head, 18f, new Color(moment.Palette.Main, 0.5f));
        SoftMeshes.DrawStreak(canvas, tail, head, 5f, new Color(moment.Palette.Core, 0.7f));
        var frame = new Transform2D(moment.Angle, Vector2.One, 0f, head);
        canvas.DrawSetTransformMatrix(frame);
        missile.Paint(canvas, moment with { Frame = frame, Radius = missileRadius, Angle = 0f });
        canvas.DrawSetTransform(Vector2.Zero);
    }
}
