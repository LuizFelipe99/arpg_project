using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class BladeVortexPainter : OrbPainter
{
    private const int InnerCount = 3;
    private const int OuterCount = 5;
    private const float TurnSpeed = 3.4f;

    protected override void PaintOrb(CanvasItem canvas, EffectMoment moment)
    {
        var radius = AreaBase.FindRadius(moment);
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, radius * 0.4f, new Color(moment.Palette.Main, 0.35f));
        PaintBlades(canvas, moment, InnerCount, radius * 0.32f, moment.ElapsedSeconds * TurnSpeed * 1.3f);
        PaintBlades(canvas, moment, OuterCount, radius * 0.7f, moment.ElapsedSeconds * TurnSpeed);
    }

    private static void PaintBlades(CanvasItem canvas, EffectMoment moment, int count, float orbitRadius, float turn)
    {
        for (var bladeIndex = 0; bladeIndex < count; bladeIndex++)
        {
            var angle = turn + Mathf.Tau * bladeIndex / count;
            SoftMeshes.DrawRibbon(canvas, orbitRadius * 1.15f, angle, new Color(moment.Palette.Core, 0.42f));
            moment.Place(canvas, Vector2.FromAngle(angle) * orbitRadius, angle + Mathf.Pi / 2f, 0.95f);
            ShapePainter.PaintDagger(canvas);
            moment.Release(canvas);
        }
    }
}
