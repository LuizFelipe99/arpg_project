using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class RotPainter : IEffectPainter
{
    private const float SplashOpacity = 0.35f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var spread = EffectMoment.EaseOut(moment.Progress * 1.2f);
        SoftMeshes.DrawRing(canvas, Vector2.Zero, moment.Radius * spread, new Color(moment.Palette.Main, 0.4f));
        EffectSheets.Mist.PaintLoop(
            canvas, EffectSheet.Around(Vector2.Zero, moment.Radius * spread * 1.12f), moment.ElapsedSeconds, moment.Palette, 0.35f);
        EffectSheets.Splash.PaintOnce(
            canvas, EffectSheet.Around(Vector2.Zero, moment.Radius * 1.02f), moment.Progress, moment.Palette, SplashOpacity);
    }
}
