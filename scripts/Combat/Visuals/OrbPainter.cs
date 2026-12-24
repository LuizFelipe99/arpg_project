using Godot;

namespace ArpgBase.Combat.Visuals;

public abstract class OrbPainter : IEffectPainter
{
    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        AreaBase.Paint(canvas, moment, 0.55f);
        PaintOrb(canvas, moment);
    }

    protected abstract void PaintOrb(CanvasItem canvas, EffectMoment moment);

    protected static void PaintSphere(CanvasItem canvas, float radius, ElementPalette palette)
    {
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, radius * 2.6f, new Color(palette.Main, 0.4f));
        canvas.DrawCircle(Vector2.Zero, radius, palette.Edge);
        canvas.DrawCircle(Vector2.Zero, radius * 0.86f, palette.Main);
        SoftMeshes.DrawGlow(canvas, new Vector2(-0.25f, -0.25f) * radius, radius * 0.95f, palette.Core);
    }
}
