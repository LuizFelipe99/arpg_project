using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class BlastPainter(bool isFiery) : IEffectPainter
{
    private const int PuffCount = 14;
    private const int SparkCount = 12;

    private static readonly Color Smoke = new(0.16f, 0.13f, 0.13f);

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        PaintBlast(canvas, isFiery ? moment with { Palette = ElementPalette.Ember } : moment);
    }

    private static void PaintBlast(CanvasItem canvas, EffectMoment moment)
    {
        var spread = EffectMoment.EaseOut(moment.Progress * 1.15f);
        SoftMeshes.DrawRing(canvas, Vector2.Zero, moment.Radius * spread, new Color(moment.Palette.Main, 0.4f));
        for (var puffIndex = 0; puffIndex < PuffCount; puffIndex++)
        {
            var position = EffectMoment.Scatter(puffIndex, PuffCount, moment.Radius * 0.78f * spread)
                + Vector2.Up * 18f * moment.Progress;
            var size = moment.Radius * (0.2f + 0.2f * spread);
            SoftMeshes.DrawGlow(canvas, position, size * 1.2f, new Color(Smoke, 0.3f * moment.Progress));
            SoftMeshes.DrawGlow(
                canvas, position, size, new Color(moment.Palette.Edge.Lerp(moment.Palette.Main, 1f - moment.Progress), 0.42f));
        }

        for (var sparkIndex = 0; sparkIndex < SparkCount; sparkIndex++)
        {
            var direction = Vector2.FromAngle(Mathf.Tau * sparkIndex / SparkCount + EffectMoment.Vary(sparkIndex) * 0.5f);
            var head = direction * moment.Radius * (0.6f + 0.35f * EffectMoment.Vary(sparkIndex + 3)) * spread;
            SoftMeshes.DrawStreak(canvas, head * 0.72f, head, 6f, new Color(moment.Palette.Core, 0.7f));
        }
    }
}
