using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class SpinCutPainter : IEffectPainter
{
    private const float TurnStart = 0.08f;
    private const float TurnEnd = 0.72f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var turn = Mathf.SmoothStep(TurnStart, TurnEnd, moment.Progress) * Mathf.Tau * moment.Side;
        var growth = Mathf.Lerp(0.72f, 1f, EffectMoment.EaseOut(moment.Progress * 1.6f));
        var head = moment.Angle + turn;
        SoftMeshes.DrawRing(canvas, Vector2.Zero, moment.Radius * growth, new Color(moment.Palette.Main, 0.25f));
        SoftMeshes.DrawRibbon(canvas, moment.Radius * growth, head, new Color(moment.Palette.Main, 0.75f), moment.Side);
        SoftMeshes.DrawRibbon(
            canvas, moment.Radius * growth * 0.86f, head - 0.12f * moment.Side, new Color(moment.Palette.Core, 0.8f), moment.Side);
        SoftMeshes.DrawRibbon(
            canvas, moment.Radius * growth * 0.7f, head - 0.4f * moment.Side, new Color(moment.Palette.Core, 0.35f), moment.Side);
    }
}
