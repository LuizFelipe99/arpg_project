using Godot;

namespace ArpgBase.World;

public static class BossLayoutGenerator
{
    private const float HorizontalRadius = 16f;
    private const float VerticalRadius = 12f;
    private const int TorchSpacing = 5;
    private const float LiquidRimStart = 0.84f;
    private const int RimGapHalfWidth = 2;

    private static readonly Vector2I PillarSize = new(2, 2);
    private static readonly Vector2I[] PillarOffsets = [new(-8, -5), new(6, -5), new(-8, 4), new(6, 4)];
    private static readonly Vector2I[] CrystalOffsets = [new(-11, -1), new(11, -1), new(0, -8), new(0, 8)];

    public static ZoneLayout Generate(ZoneDefinition definition)
    {
        var layout = new ZoneLayout(definition.Width, definition.Height);
        var center = new Vector2I(layout.Width, layout.Height) / 2;
        CarveArena(layout, center);
        PlacePillars(layout, center);
        if (definition.Liquid is not null)
        {
            FloodRim(layout, center);
        }

        layout.CrystalCells.AddRange(CrystalOffsets.Select(offset => center + offset));
        layout.EntryCell = center + Vector2I.Down * 10;
        layout.ExitCell = center + Vector2I.Up * 9;
        PlaceTorches(layout);
        return layout;
    }

    private static void CarveArena(ZoneLayout layout, Vector2I center)
    {
        foreach (var cell in ZoneLayout.EnumerateCells(new Rect2I(0, 0, layout.Width, layout.Height)))
        {
            if (NormalizedOffset(cell, center).LengthSquared() <= 1f)
            {
                layout.SetWalkable(cell, true);
            }
        }
    }

    private static void FloodRim(ZoneLayout layout, Vector2I center)
    {
        var rimCells = ZoneLayout.EnumerateCells(new Rect2I(0, 0, layout.Width, layout.Height))
            .Where(layout.IsWalkable)
            .Where(cell => Math.Abs(cell.X - center.X) > RimGapHalfWidth)
            .Where(cell => NormalizedOffset(cell, center).Length() > LiquidRimStart)
            .ToList();
        rimCells.ForEach(layout.Flood);
    }

    private static Vector2 NormalizedOffset(Vector2I cell, Vector2I center)
    {
        return (Vector2)(cell - center) / new Vector2(HorizontalRadius, VerticalRadius);
    }

    private static void PlacePillars(ZoneLayout layout, Vector2I center)
    {
        foreach (var pillarOffset in PillarOffsets)
        {
            foreach (var cell in ZoneLayout.EnumerateCells(new Rect2I(center + pillarOffset, PillarSize)))
            {
                layout.SetWalkable(cell, false);
                layout.PillarCells.Add(cell);
            }
        }
    }

    private static void PlaceTorches(ZoneLayout layout)
    {
        for (var column = TorchSpacing; column < layout.Width; column += TorchSpacing)
        {
            for (var row = 0; row < layout.Height / 2; row++)
            {
                var cell = new Vector2I(column, row);
                if (!layout.IsWallFront(cell) || layout.PillarCells.Contains(cell))
                {
                    continue;
                }

                layout.TorchCells.Add(cell);
                break;
            }
        }
    }
}
