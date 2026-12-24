using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class CurseWavePainter : IEffectPainter
{
    private const int WispCount = 12;
    private const int SmokeCount = 14;
    private const int TailCount = 6;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var spread = EffectMoment.EaseOut(moment.Progress);
        SoftMeshes.DrawRing(canvas, Vector2.Zero, moment.Radius * spread, new Color(moment.Palette.Main, 0.5f));
        for (var smokeIndex = 0; smokeIndex < SmokeCount; smokeIndex++)
        {
            var position = EffectMoment.Scatter(smokeIndex, SmokeCount, moment.Radius * 0.8f * spread);
            SoftMeshes.DrawGlow(
                canvas, position, moment.Radius * (0.2f + 0.16f * spread), new Color(moment.Palette.Edge, 0.32f));
        }

        for (var wispIndex = 0; wispIndex < WispCount; wispIndex++)
        {
            PaintWisp(canvas, moment, wispIndex);
        }
    }

    private static void PaintWisp(CanvasItem canvas, EffectMoment moment, int wispIndex)
    {
        for (var tailIndex = TailCount - 1; tailIndex >= 0; tailIndex--)
        {
            var spread = EffectMoment.EaseOut(Mathf.Max(0f, moment.Progress - tailIndex * 0.022f));
            var angle = Mathf.Tau * wispIndex / WispCount + spread * 1.5f;
            var position = Vector2.FromAngle(angle) * moment.Radius * 0.92f * spread;
            var fade = 1f - (float)tailIndex / TailCount;
            SoftMeshes.DrawGlow(canvas, position, 13f * fade, new Color(moment.Palette.Main, 0.75f * fade));
            if (tailIndex == 0)
            {
                canvas.DrawCircle(position, 3.2f, moment.Palette.Core);
            }
        }
    }
}
