using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class BreathPainter : IEffectPainter
{
    private const int PuffCount = 42;
    private const int SparkCount = 10;
    private const float EmissionShare = 0.5f;
    private const float HalfAngle = 0.5f;
    private const float StartDistance = 0.1f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        for (var puffIndex = 0; puffIndex < PuffCount; puffIndex++)
        {
            PaintPuff(canvas, moment, puffIndex);
        }

        for (var sparkIndex = 0; sparkIndex < SparkCount; sparkIndex++)
        {
            var life = FindLife(moment, sparkIndex, SparkCount);
            if (life is <= 0f or >= 1f)
            {
                continue;
            }

            var angle = moment.Angle + (EffectMoment.Vary(sparkIndex) * 2f - 1f) * HalfAngle;
            var head = Vector2.FromAngle(angle) * moment.Radius * EffectMoment.EaseOut(life);
            SoftMeshes.DrawStreak(canvas, head * 0.84f, head, 5f, new Color(moment.Palette.Core, 0.6f * (1f - life)));
        }
    }

    private static float FindLife(EffectMoment moment, int index, int count)
    {
        return (moment.Progress - EmissionShare * index / count) / (1f - EmissionShare);
    }

    private static void PaintPuff(CanvasItem canvas, EffectMoment moment, int puffIndex)
    {
        var life = FindLife(moment, puffIndex, PuffCount);
        if (life is <= 0f or >= 1f)
        {
            return;
        }

        var distance = moment.Radius * Mathf.Lerp(StartDistance, 0.95f, Mathf.Lerp(life, EffectMoment.EaseOut(life), 0.35f));
        var sway = Mathf.Sin(moment.ElapsedSeconds * 9f + puffIndex) * 0.05f;
        var angle = moment.Angle + (EffectMoment.Vary(puffIndex) * 2f - 1f) * HalfAngle * 0.85f + sway;
        var size = moment.Radius * Mathf.Lerp(0.07f, 0.24f, life);
        var fade = 1f - life;
        var color = life < 0.35f
            ? moment.Palette.Core.Lerp(moment.Palette.Main, life / 0.35f)
            : moment.Palette.Main.Lerp(moment.Palette.Edge, (life - 0.35f) / 0.65f);
        SoftMeshes.DrawGlow(canvas, Vector2.FromAngle(angle) * distance, size, new Color(color, 0.7f * fade));
    }
}
