using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class SweepPainter : IEffectPainter
{
    private const float HalfAngle = 0.75f;
    private const float SweepShare = 0.5f;
    private const int WispCount = 7;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var sweep = EffectMoment.EaseOut(moment.Progress / SweepShare);
        var head = moment.Angle + Mathf.Lerp(-HalfAngle - 0.6f, HalfAngle + 0.15f, sweep) * moment.Side;
        SoftMeshes.DrawRibbon(canvas, moment.Radius, head, new Color(moment.Palette.Edge, 0.7f), moment.Side);
        SoftMeshes.DrawRibbon(
            canvas, moment.Radius * 0.95f, head - 0.05f * moment.Side, new Color(moment.Palette.Main, 0.85f), moment.Side);
        SoftMeshes.DrawRibbon(
            canvas, moment.Radius * 0.86f, head - 0.15f * moment.Side, new Color(moment.Palette.Core, 0.7f), moment.Side);
        SoftMeshes.DrawRibbon(
            canvas, moment.Radius * 0.66f, head - 0.4f * moment.Side, new Color(moment.Palette.Main, 0.35f), moment.Side);
        for (var wispIndex = 0; wispIndex < WispCount; wispIndex++)
        {
            var angle = moment.Angle + (2f * wispIndex / (WispCount - 1) - 1f) * HalfAngle * sweep;
            var distance = moment.Radius * (0.55f + 0.3f * EffectMoment.Vary(wispIndex));
            var position = Vector2.FromAngle(angle) * distance + Vector2.Up * 22f * moment.Progress;
            SoftMeshes.DrawGlow(canvas, position, 14f, new Color(moment.Palette.Main, 0.5f));
        }
    }
}
