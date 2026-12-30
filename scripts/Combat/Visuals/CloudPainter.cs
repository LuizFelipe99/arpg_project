using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class CloudPainter : IEffectPainter
{
    private const int PuffCount = 4;
    private const int BubbleCount = 9;
    private const int FrameStride = 3;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        AreaBase.Paint(canvas, moment, 0.7f);
        var radius = AreaBase.FindRadius(moment);
        EffectSheets.Mist.PaintLoop(
            canvas, EffectSheet.Around(Vector2.Zero, radius * 1.22f), moment.ElapsedSeconds * 0.5f, moment.Palette, 0.75f);
        for (var puffIndex = 0; puffIndex < PuffCount; puffIndex++)
        {
            var phase = moment.ElapsedSeconds * 0.4f + Mathf.Tau * puffIndex / PuffCount;
            var position = Vector2.FromAngle(phase) * radius * 0.42f;
            EffectSheets.Mist.PaintLoop(
                canvas,
                EffectSheet.Around(position, radius * 0.72f),
                moment.ElapsedSeconds * 0.6f,
                moment.Palette,
                0.5f,
                (puffIndex + 1) * FrameStride);
        }

        BubblePainter.Paint(canvas, moment, BubbleCount, radius * 0.75f);
    }
}
