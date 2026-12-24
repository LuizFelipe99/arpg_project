using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class CutsPainter(int cutCount) : IEffectPainter
{
    private const float Stagger = 0.14f;
    private const float CutShare = 0.34f;
    private const float FirstAngle = -0.7f;
    private const float AngleStep = 1.75f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        for (var cutIndex = 0; cutIndex < cutCount; cutIndex++)
        {
            var ratio = (moment.Progress - cutIndex * Stagger) / CutShare;
            if (ratio > 0f)
            {
                PaintCut(canvas, moment, cutIndex, Mathf.Min(1f, ratio));
            }
        }
    }

    private static void PaintCut(CanvasItem canvas, EffectMoment moment, int cutIndex, float ratio)
    {
        var direction = Vector2.FromAngle(FirstAngle + cutIndex * AngleStep);
        var reach = EffectMoment.EaseOut(ratio);
        var tail = -direction * moment.Radius;
        var head = tail + direction * moment.Radius * 2f * reach;
        SoftMeshes.DrawStreak(canvas, tail, head, moment.Radius * 0.42f, new Color(moment.Palette.Main, 0.6f));
        SoftMeshes.DrawStreak(canvas, tail, head, moment.Radius * 0.16f, new Color(moment.Palette.Core, 0.95f));
    }
}
