using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class FlamePainter(bool isOrbiting) : IEffectPainter
{
    private const int FlameCount = 13;
    private const int FrameStride = 5;
    private const float OrbitSpeed = 0.8f;
    private const float RiseDistance = 6f;

    private static readonly Vector2 FlameSize = new(84f, 112f);
    private static readonly Vector2 BaseAnchor = new(0.5f, 0.82f);

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        AreaBase.Paint(canvas, moment);
        var radius = AreaBase.FindRadius(moment);
        foreach (var (flameIndex, position) in ListPositions(radius, moment))
        {
            var life = moment.Cycle(flameIndex, 0.7f);
            var size = Mathf.Sqrt(Mathf.Sin(life * Mathf.Pi)) * (0.6f + 0.4f * EffectMoment.Vary(flameIndex));
            PaintFlame(canvas, position + Vector2.Up * life * RiseDistance, size, flameIndex, moment);
        }
    }

    public static void PaintFlame(CanvasItem canvas, Vector2 position, float size, int index, EffectMoment moment)
    {
        if (size < 0.08f)
        {
            return;
        }

        SoftMeshes.DrawGlow(canvas, position, 38f * size, new Color(moment.Palette.Main, 0.24f));
        EffectSheets.Flame.PaintLoop(
            canvas,
            EffectSheet.Anchored(position, FlameSize * size, BaseAnchor),
            moment.ElapsedSeconds,
            moment.Palette,
            0.95f,
            index * FrameStride);
    }

    private IEnumerable<(int Index, Vector2 Position)> ListPositions(float radius, EffectMoment moment)
    {
        return Enumerable.Range(0, FlameCount)
            .Select(flameIndex => (Index: flameIndex, Position: FindPosition(flameIndex, radius, moment)))
            .OrderBy(flame => flame.Position.Y);
    }

    private Vector2 FindPosition(int flameIndex, float radius, EffectMoment moment)
    {
        return isOrbiting
            ? Vector2.FromAngle(Mathf.Tau * flameIndex / FlameCount + moment.ElapsedSeconds * OrbitSpeed) * radius * 0.85f
            : EffectMoment.Scatter(flameIndex, FlameCount, radius * 0.9f);
    }
}
