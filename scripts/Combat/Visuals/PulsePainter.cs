using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class PulsePainter(int ringCount, bool isInward) : IEffectPainter
{
    private const float Stagger = 0.16f;
    private const float InnerRatio = 0.15f;
    private const int MoteCount = 12;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, moment.Radius * 0.6f, new Color(moment.Palette.Main, 0.16f));
        for (var ringIndex = 0; ringIndex < ringCount; ringIndex++)
        {
            var ratio = (moment.Progress - ringIndex * Stagger) / (1f - Stagger * (ringCount - 1));
            if (ratio is > 0f and < 1f)
            {
                PaintRing(canvas, moment, ratio);
            }
        }

        if (isInward)
        {
            PaintMotes(canvas, moment);
        }
    }

    private void PaintRing(CanvasItem canvas, EffectMoment moment, float ratio)
    {
        var travel = isInward ? 1f - ratio * ratio : EffectMoment.EaseOut(ratio);
        var opacity = 0.55f * Mathf.Sin(Mathf.Pi * Mathf.Sqrt(ratio));
        var radius = moment.Radius * Mathf.Lerp(InnerRatio, 1f, travel);
        SoftMeshes.DrawRing(canvas, Vector2.Zero, radius, new Color(moment.Palette.Main, opacity));
        SoftMeshes.DrawRing(canvas, Vector2.Zero, radius * 0.96f, new Color(moment.Palette.Core, opacity * 0.5f));
    }

    private static void PaintMotes(CanvasItem canvas, EffectMoment moment)
    {
        for (var moteIndex = 0; moteIndex < MoteCount; moteIndex++)
        {
            var travel = moment.Progress * moment.Progress;
            var angle = Mathf.Tau * moteIndex / MoteCount + travel * 1.4f;
            var head = Vector2.FromAngle(angle) * moment.Radius * Mathf.Lerp(0.8f, 0.12f, travel);
            SoftMeshes.DrawStreak(canvas, head * 1.22f, head, 5f, new Color(moment.Palette.Core, 0.6f));
        }
    }
}
