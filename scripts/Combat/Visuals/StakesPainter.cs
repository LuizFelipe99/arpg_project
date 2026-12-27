using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class StakesPainter : IEffectPainter
{
    private const int StakeCount = 16;
    private const float RiseSeconds = 0.3f;
    private const float Stagger = 0.018f;

    private static readonly Color Outline = new(0.13f, 0.09f, 0.06f);
    private static readonly Color Wood = new(0.5f, 0.36f, 0.22f);
    private static readonly Color Light = new(0.74f, 0.58f, 0.38f);

    private static readonly Vector2[] Stake = [new(0f, -34f), new(8f, 2f), new(0f, 5f), new(-8f, 2f)];
    private static readonly Vector2[] Side = [new(0f, -30f), new(0f, 3f), new(-6f, 1f)];

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        AreaBase.Paint(canvas, moment, 0.8f);
        for (var stakeIndex = 0; stakeIndex < StakeCount; stakeIndex++)
        {
            var rise = EffectMoment.Overshoot((moment.ElapsedSeconds - stakeIndex * Stagger) / RiseSeconds);
            var position = EffectMoment.Scatter(stakeIndex, StakeCount, moment.Radius * 0.88f);
            var size = Mathf.Max(0.05f, rise) * (0.8f + 0.35f * EffectMoment.Vary(stakeIndex));
            var tilt = position.X / moment.Radius * 0.35f;
            SoftMeshes.DrawGlow(canvas, position, 15f, new Color(0f, 0f, 0f, 0.4f));
            PolygonMeshCache.Draw(canvas, Stake, position, tilt, size * 1.18f, Outline);
            PolygonMeshCache.Draw(canvas, Stake, position, tilt, size, Wood);
            PolygonMeshCache.Draw(canvas, Side, position, tilt, size, Light);
        }
    }
}
