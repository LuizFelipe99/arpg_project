using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class SunPainter : OrbPainter
{
    private const float CoreRadius = 34f;

    protected override void PaintOrb(CanvasItem canvas, EffectMoment moment)
    {
        PaintSphere(canvas, CoreRadius + Mathf.Sin(moment.ElapsedSeconds * 2.5f), moment);
    }
}
