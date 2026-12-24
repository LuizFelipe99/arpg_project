using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class HammerFallPainter : IEffectPainter
{
    private const float FallShare = 0.3f;
    private const float FallHeight = 150f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var fall = Mathf.Min(1f, moment.Progress / FallShare);
        var height = FallHeight * (1f - fall * fall);
        SoftMeshes.DrawStreak(
            canvas, Vector2.Up * (height + 130f), Vector2.Up * height, 44f, new Color(moment.Palette.Main, 0.35f));
        if (fall >= 1f)
        {
            var spread = EffectMoment.EaseOut((moment.Progress - FallShare) / (1f - FallShare));
            SoftMeshes.DrawRing(canvas, Vector2.Zero, moment.Radius * spread, new Color(moment.Palette.Main, 0.55f));
        }

        moment.Place(canvas, Vector2.Up * height, 0f, 1.15f);
        ShapePainter.PaintHammer(canvas, moment.Palette);
        moment.Release(canvas);
    }
}
