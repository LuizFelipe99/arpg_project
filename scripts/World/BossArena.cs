using Godot;

namespace ArpgBase.World;

public static class BossArena
{
    private const float InwardStep = 0.06f;

    public static readonly Vector2 Radii =
        new Vector2(BossLayoutGenerator.HorizontalRadius, BossLayoutGenerator.VerticalRadius) * ZoneLayout.CellSize;

    public static Vector2 FindSpot(ZoneLayout layout, float angle, float radiusShare)
    {
        var center = layout.Bounds.GetCenter();
        for (var share = radiusShare; share > 0f; share -= InwardStep)
        {
            var spot = center + Vector2.FromAngle(angle) * Radii * share;
            if (layout.IsOpenAround(ZoneLayout.ToCell(spot)))
            {
                return spot;
            }
        }

        return center;
    }
}
