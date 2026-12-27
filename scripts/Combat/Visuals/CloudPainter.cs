using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class CloudPainter : IEffectPainter
{
    private const int PuffCount = 16;
    private const int BubbleCount = 9;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        AreaBase.Paint(canvas, moment, 0.7f);
        var radius = AreaBase.FindRadius(moment);
        for (var puffIndex = 0; puffIndex < PuffCount; puffIndex++)
        {
            var phase = moment.ElapsedSeconds * 0.7f + puffIndex * 1.9f;
            var drift = new Vector2(Mathf.Sin(phase) * 12f, Mathf.Cos(phase * 0.8f) * 8f);
            var size = radius * (0.34f + 0.07f * Mathf.Sin(phase * 1.3f));
            var color = puffIndex % 3 == 0 ? moment.Palette.Main : moment.Palette.Edge;
            SoftMeshes.DrawGlow(
                canvas, EffectMoment.Scatter(puffIndex, PuffCount, radius * 0.78f) + drift, size, new Color(color, 0.4f));
        }

        BubblePainter.Paint(canvas, moment, BubbleCount, radius * 0.75f);
    }
}
