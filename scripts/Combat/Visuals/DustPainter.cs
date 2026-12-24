using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class DustPainter : IEffectPainter
{
    private const int PuffCount = 12;

    private static readonly Color Dust = new(0.72f, 0.64f, 0.52f);

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var spread = EffectMoment.EaseOut(moment.Progress);
        for (var puffIndex = 0; puffIndex < PuffCount; puffIndex++)
        {
            var angle = Mathf.Tau * puffIndex / PuffCount + EffectMoment.Vary(puffIndex) * 0.5f;
            var reach = moment.Radius * (0.55f + 0.4f * EffectMoment.Vary(puffIndex + 4)) * spread;
            var position = Vector2.FromAngle(angle) * reach + Vector2.Up * 10f * spread;
            SoftMeshes.DrawGlow(canvas, position, 12f + 16f * spread, new Color(Dust, 0.42f));
        }
    }
}
