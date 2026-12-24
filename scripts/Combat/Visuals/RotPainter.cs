using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class RotPainter : IEffectPainter
{
    private const int PuffCount = 18;
    private const int DropCount = 16;
    private const float DropHeight = 46f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var spread = EffectMoment.EaseOut(moment.Progress * 1.2f);
        SoftMeshes.DrawRing(canvas, Vector2.Zero, moment.Radius * spread, new Color(moment.Palette.Main, 0.4f));
        for (var puffIndex = 0; puffIndex < PuffCount; puffIndex++)
        {
            var position = EffectMoment.Scatter(puffIndex, PuffCount, moment.Radius * 0.85f * spread);
            var color = puffIndex % 3 == 0 ? moment.Palette.Main : moment.Palette.Edge;
            SoftMeshes.DrawGlow(
                canvas,
                position + Vector2.Up * 16f * moment.Progress,
                moment.Radius * (0.18f + 0.18f * spread),
                new Color(color, 0.4f));
        }

        for (var dropIndex = 0; dropIndex < DropCount; dropIndex++)
        {
            var angle = Mathf.Tau * dropIndex / DropCount + EffectMoment.Vary(dropIndex);
            var reach = moment.Radius * (0.45f + 0.5f * EffectMoment.Vary(dropIndex + 5));
            var arc = Mathf.Sin(spread * Mathf.Pi) * DropHeight;
            var position = Vector2.FromAngle(angle) * reach * spread + Vector2.Up * arc;
            var size = 2.5f + 3.5f * EffectMoment.Vary(dropIndex + 2);
            canvas.DrawCircle(position, size, moment.Palette.Main);
            canvas.DrawCircle(position + new Vector2(-0.3f, -0.3f) * size, size * 0.4f, moment.Palette.Core);
        }
    }
}
