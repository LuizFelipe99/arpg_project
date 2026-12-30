using Godot;

namespace ArpgBase.Combat.Visuals;

public abstract class OrbPainter : IEffectPainter
{
    private const float SphereShare = 0.6f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        AreaBase.Paint(canvas, moment, 0.55f);
        PaintOrb(canvas, moment);
    }

    protected abstract void PaintOrb(CanvasItem canvas, EffectMoment moment);

    protected static void PaintSphere(CanvasItem canvas, float radius, EffectMoment moment)
    {
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, radius * 2.8f, new Color(moment.Palette.Main, 0.35f));
        EffectSheets.Plasma.PaintLoop(
            canvas, EffectSheet.Around(Vector2.Zero, radius / SphereShare), moment.ElapsedSeconds * 0.7f, moment.Palette);
    }
}
