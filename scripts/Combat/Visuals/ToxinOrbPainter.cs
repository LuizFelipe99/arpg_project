using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class ToxinOrbPainter : OrbPainter
{
    private const int LobeCount = 6;
    private const float CoreRadius = 21f;

    protected override void PaintOrb(CanvasItem canvas, EffectMoment moment)
    {
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, CoreRadius * 2.8f, new Color(moment.Palette.Main, 0.4f));
        PaintLobes(canvas, moment, moment.Palette.Edge, 1f);
        PaintLobes(canvas, moment, moment.Palette.Main, 0.84f);
        SoftMeshes.DrawGlow(canvas, new Vector2(-6f, -7f), CoreRadius * 0.8f, new Color(moment.Palette.Core, 0.9f));
        BubblePainter.Paint(canvas, moment, 8, CoreRadius * 1.5f);
    }

    private static void PaintLobes(CanvasItem canvas, EffectMoment moment, Color color, float scale)
    {
        for (var lobeIndex = 0; lobeIndex < LobeCount; lobeIndex++)
        {
            var angle = Mathf.Tau * lobeIndex / LobeCount + moment.ElapsedSeconds * 0.5f;
            var distance = CoreRadius * (0.42f + 0.12f * Mathf.Sin(moment.ElapsedSeconds * 2.6f + lobeIndex * 2.1f));
            canvas.DrawCircle(Vector2.FromAngle(angle) * distance, CoreRadius * 0.72f * scale, color);
        }
    }
}
