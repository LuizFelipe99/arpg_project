using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class FlamePainter(bool isOrbiting) : IEffectPainter
{
    private const int FlameCount = 18;
    private const float OrbitSpeed = 0.8f;
    private const float RiseDistance = 12f;

    private static readonly Vector2[] Outline =
    [
        new(0f, -44f), new(6f, -28f), new(15f, -14f), new(14f, 0f), new(7f, 8f),
        new(-7f, 8f), new(-14f, 0f), new(-13f, -13f), new(-7f, -20f)
    ];

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        AreaBase.Paint(canvas, moment);
        var radius = AreaBase.FindRadius(moment);
        for (var flameIndex = 0; flameIndex < FlameCount; flameIndex++)
        {
            var life = moment.Cycle(flameIndex, 0.95f);
            var size = Mathf.Sin(life * Mathf.Pi) * (0.7f + 0.45f * EffectMoment.Vary(flameIndex));
            var position = FindPosition(flameIndex, radius, moment) + Vector2.Up * life * RiseDistance;
            var sway = Mathf.Sin(moment.ElapsedSeconds * 3f + flameIndex * 1.7f) * 0.14f;
            PaintFlame(canvas, new Flame(position, sway, size), moment.Palette);
        }
    }

    public static void PaintFlame(CanvasItem canvas, Flame flame, ElementPalette palette)
    {
        if (flame.Size < 0.05f)
        {
            return;
        }

        SoftMeshes.DrawGlow(
            canvas, flame.Position + Vector2.Up * 14f * flame.Size, 34f * flame.Size, new Color(palette.Main, 0.22f));
        PolygonMeshCache.Draw(canvas, Outline, flame.Position, flame.Sway, flame.Size, new Color(palette.Edge, 0.85f));
        PolygonMeshCache.Draw(canvas, Outline, flame.Position, flame.Sway, flame.Size * 0.65f, new Color(palette.Main, 0.9f));
        PolygonMeshCache.Draw(canvas, Outline, flame.Position, flame.Sway, flame.Size * 0.35f, palette.Core);
    }

    private Vector2 FindPosition(int flameIndex, float radius, EffectMoment moment)
    {
        return isOrbiting
            ? Vector2.FromAngle(Mathf.Tau * flameIndex / FlameCount + moment.ElapsedSeconds * OrbitSpeed) * radius * 0.85f
            : EffectMoment.Scatter(flameIndex, FlameCount, radius * 0.92f);
    }
}

public readonly record struct Flame(Vector2 Position, float Sway, float Size);
