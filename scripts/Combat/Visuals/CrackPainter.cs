using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class CrackPainter(bool isBurning) : IEffectPainter
{
    private const int CrackCount = 8;
    private const int SegmentCount = 6;
    private const int DustCount = 14;
    private const float GrowSeconds = 0.28f;
    private const float EmberSpeed = 1.6f;

    private static readonly Color Earth = new(0.09f, 0.06f, 0.05f, 0.85f);
    private static readonly Color Dust = new(0.72f, 0.64f, 0.52f);
    private static readonly ElementPalette Ember = new(
        new Color(0.78f, 0.22f, 0.05f), new Color(1f, 0.52f, 0.14f), new Color(1f, 0.88f, 0.5f));

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var reach = EffectMoment.EaseOut(moment.ElapsedSeconds / GrowSeconds);
        var glow = isBurning ? Ember.Main : moment.Palette.Main;
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, moment.Radius * reach, new Color(isBurning ? Ember.Edge : Earth, 0.3f));
        SoftMeshes.DrawRing(
            canvas, Vector2.Zero, moment.Radius * (isBurning ? 1f : reach), new Color(glow, isBurning ? 0.35f : 0.45f));
        for (var crackIndex = 0; crackIndex < CrackCount; crackIndex++)
        {
            PaintCrack(canvas, moment, crackIndex, reach);
        }

        if (!isBurning)
        {
            PaintDust(canvas, moment);
        }
    }

    private void PaintCrack(CanvasItem canvas, EffectMoment moment, int crackIndex, float reach)
    {
        var angle = moment.Angle + Mathf.Tau * (crackIndex + 0.3f * EffectMoment.Vary(crackIndex)) / CrackCount;
        var length = moment.Radius * (0.72f + 0.26f * EffectMoment.Vary(crackIndex + 3)) * reach;
        var warmth = 0.7f + 0.3f * Mathf.Sin(moment.ElapsedSeconds * EmberSpeed + crackIndex);
        var glow = isBurning ? new Color(Ember.Main, warmth) : new Color(moment.Palette.Main, 0.55f);
        var start = Vector2.Zero;
        for (var segmentIndex = 1; segmentIndex <= SegmentCount; segmentIndex++)
        {
            var ratio = (float)segmentIndex / SegmentCount;
            var bend = (EffectMoment.Vary(crackIndex * SegmentCount + segmentIndex) - 0.5f) * 0.5f;
            var end = Vector2.FromAngle(angle + bend) * length * ratio;
            canvas.DrawLine(start, end, Earth, Mathf.Lerp(11f, 3f, ratio));
            canvas.DrawLine(start, end, glow, Mathf.Lerp(4.5f, 1f, ratio));
            start = end;
            if (isBurning && segmentIndex % 2 == 0)
            {
                PaintEmber(canvas, moment, crackIndex * SegmentCount + segmentIndex, end);
            }
        }
    }

    private static void PaintEmber(CanvasItem canvas, EffectMoment moment, int index, Vector2 position)
    {
        var life = moment.Cycle(index, 0.9f);
        var sway = Mathf.Sin(moment.ElapsedSeconds * 3f + index) * 0.14f;
        var size = Mathf.Sin(life * Mathf.Pi) * (0.55f + 0.45f * EffectMoment.Vary(index));
        FlamePainter.PaintFlame(canvas, new Flame(position + Vector2.Up * life * 8f, sway, size), Ember);
    }

    private static void PaintDust(CanvasItem canvas, EffectMoment moment)
    {
        var spread = EffectMoment.EaseOut(moment.Progress);
        for (var dustIndex = 0; dustIndex < DustCount; dustIndex++)
        {
            var angle = Mathf.Tau * dustIndex / DustCount + EffectMoment.Vary(dustIndex) * 0.4f;
            var position = Vector2.FromAngle(angle) * moment.Radius * Mathf.Lerp(0.25f, 0.95f, spread);
            SoftMeshes.DrawGlow(
                canvas, position + Vector2.Up * 14f * spread, 16f + 20f * spread, new Color(Dust, 0.38f * (1f - spread * 0.6f)));
        }
    }
}
