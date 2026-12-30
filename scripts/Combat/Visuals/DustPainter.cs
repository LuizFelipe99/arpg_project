using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class DustPainter : IEffectPainter
{
    private const int PuffCount = 12;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        PuffPainter.PaintRing(canvas, moment.Radius, moment.Progress, PuffCount, 0.75f);
    }
}
