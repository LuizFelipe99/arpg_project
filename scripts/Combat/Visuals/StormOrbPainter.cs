using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class StormOrbPainter : OrbPainter
{
    private const float CoreRadius = 24f;

    protected override void PaintOrb(CanvasItem canvas, EffectMoment moment)
    {
        PaintSphere(canvas, CoreRadius, moment);
        EffectSheets.Arcs.PaintLoop(
            canvas, EffectSheet.Around(Vector2.Zero, CoreRadius * 2.5f), moment.ElapsedSeconds * 0.8f, moment.Palette);
    }
}
