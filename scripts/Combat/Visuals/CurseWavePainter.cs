using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class CurseWavePainter : IEffectPainter
{
    private const float WaveOpacity = 0.6f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var spread = EffectMoment.EaseOut(moment.Progress);
        SoftMeshes.DrawRing(canvas, Vector2.Zero, moment.Radius * spread, new Color(moment.Palette.Main, 0.5f));
        EffectSheets.Mist.PaintLoop(
            canvas, EffectSheet.Around(Vector2.Zero, moment.Radius * spread * 1.1f), moment.ElapsedSeconds, moment.Palette, 0.45f);
        EffectSheets.GhostBurst.PaintOnce(
            canvas, EffectSheet.Around(Vector2.Zero, moment.Radius * 1.06f), moment.Progress, moment.Palette, WaveOpacity);
    }
}
