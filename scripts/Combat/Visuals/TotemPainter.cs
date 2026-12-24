using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class TotemPainter : OrbPainter
{
    private const float RiseSeconds = 0.35f;
    private const float WavesPerSecond = 0.8f;

    protected override void PaintOrb(CanvasItem canvas, EffectMoment moment)
    {
        var wave = moment.Cycle(0, WavesPerSecond);
        SoftMeshes.DrawRing(
            canvas, Vector2.Zero, moment.Radius * EffectMoment.EaseOut(wave), new Color(moment.Palette.Core, 0.4f * (1f - wave)));
        SoftMeshes.DrawGlow(canvas, new Vector2(0f, 14f), 34f, new Color(0f, 0f, 0f, 0.5f));
        var rise = Mathf.Max(0.05f, EffectMoment.Overshoot(moment.ElapsedSeconds / RiseSeconds));
        var warmth = 0.7f + 0.3f * Mathf.Sin(moment.ElapsedSeconds * 2.5f);
        SoftMeshes.DrawGlow(canvas, new Vector2(0f, -26f), 62f, new Color(1f, 0.72f, 0.32f, 0.2f * warmth));
        moment.Place(canvas, new Vector2(0f, 14f * (1f - rise)), 0f, rise);
        ShapePainter.PaintTotem(canvas, new Color(1f, 0.78f, 0.4f, warmth));
        moment.Release(canvas);
    }
}
