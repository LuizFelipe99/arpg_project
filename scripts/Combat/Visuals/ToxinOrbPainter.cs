using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class ToxinOrbPainter : OrbPainter
{
    private const float CoreRadius = 25f;

    protected override void PaintOrb(CanvasItem canvas, EffectMoment moment)
    {
        EffectSheets.Mist.PaintLoop(
            canvas, EffectSheet.Around(Vector2.Zero, CoreRadius * 2.7f), moment.ElapsedSeconds * 0.6f, moment.Palette, 0.7f);
        PaintSphere(canvas, CoreRadius, moment);
        BubblePainter.Paint(canvas, moment, 8, CoreRadius * 1.5f);
    }
}
