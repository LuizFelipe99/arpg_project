using Godot;

namespace ArpgBase.World;

public static class TownLayoutGenerator
{
    private const int BorderThickness = 4;
    private const int PlazaRadius = 7;
    private const int StreetRadius = 1;
    private const int TorchSpacing = 7;
    private const int CenterRow = 15;

    private static readonly Vector2I HouseSize = new(4, 2);

    private static readonly Vector2I PoolSize = new(4, 2);
    private static readonly Vector2I YardOffset = new(0, 15);
    private static readonly Rect2I YardArea = new(-10, -4, 21, 9);
    private static readonly Vector2I MarketOffset = new(-8, 3);
    private static readonly Rect2I MarketArea = new(-2, -2, 5, 4);

    private static readonly Vector2I[] PoolOffsets =
    [
        new(-16, 10), new(13, 10), new(-17, 16), new(14, 16), new(8, 6), new(-12, -4), new(9, -4)
    ];

    private static readonly Vector2I[] TrainingGroupOffsets =
    [
        new(-2, -2), new(0, -2), new(2, -2),
        new(-3, 0), new(-1, 0), new(1, 0), new(3, 0),
        new(-2, 2), new(0, 2), new(2, 2),
        new(-7, 0), new(7, 0)
    ];

    private static readonly Vector2I[] HouseOffsets =
    [
        new(-16, -6), new(-9, -8), new(6, -8), new(13, -6),
        new(-16, 4), new(13, 4)
    ];

    public static ZoneLayout Generate(ZoneDefinition definition)
    {
        var layout = new ZoneLayout(definition.Width, definition.Height);
        var townArea = new Rect2I(0, 0, layout.Width, layout.Height).Grow(-BorderThickness);
        var center = new Vector2I(layout.Width / 2, CenterRow);
        layout.Carve(townArea);
        PaveStreets(layout, townArea, center);
        Reserve(layout, layout.Houses, HouseOffsets.Select(offset => new Rect2I(center + offset, HouseSize)));
        if (definition.PoolTexturePath is not null || definition.Liquid is not null)
        {
            Reserve(layout, layout.Pools, PoolOffsets.Select(offset => new Rect2I(center + offset, PoolSize)));
        }

        if (definition.Liquid is not null)
        {
            FloodPools(layout);
        }

        PlaceTorches(layout, townArea);
        layout.FountainCell = center + Vector2I.Left * 4;
        layout.WorkbenchCell = center + Vector2I.Up * 4;
        layout.StashCell = center + new Vector2I(4, -4);
        layout.MerchantCell = center + new Vector2I(-4, -4);
        layout.HunterCell = center + new Vector2I(5, 4);
        layout.MarketCell = center + MarketOffset;
        layout.WaypointCell = center + Vector2I.Right * 4;
        layout.RiftCell = center + new Vector2I(0, -7);
        layout.TrainingCell = center + new Vector2I(-5, 5);
        layout.TrainingGroupCells.AddRange(TrainingGroupOffsets.Select(offset => center + YardOffset + offset));
        layout.EntryCell = center + Vector2I.Down * 3;
        return layout;
    }

    private static void PaveStreets(ZoneLayout layout, Rect2I townArea, Vector2I center)
    {
        foreach (var cell in ZoneLayout.EnumerateCells(townArea))
        {
            var offset = cell - center;
            var isPlaza = offset.LengthSquared() <= PlazaRadius * PlazaRadius;
            var isStreet = Math.Abs(offset.Y) <= StreetRadius;
            var isYardStreet = Math.Abs(offset.X) <= StreetRadius && offset.Y > 0 && offset.Y < YardOffset.Y;
            var isYard = YardArea.HasPoint(offset - YardOffset);
            var isMarket = MarketArea.HasPoint(offset - MarketOffset);
            if (isPlaza || isStreet || isYardStreet || isYard || isMarket)
            {
                layout.PavedCells.Add(cell);
            }
        }
    }

    private static void Reserve(ZoneLayout layout, List<Rect2I> reservedAreas, IEnumerable<Rect2I> areas)
    {
        foreach (var area in areas)
        {
            reservedAreas.Add(area);
            foreach (var cell in ZoneLayout.EnumerateCells(area))
            {
                layout.SetWalkable(cell, false);
                layout.HiddenBlockedCells.Add(cell);
            }
        }
    }

    private static void PlaceTorches(ZoneLayout layout, Rect2I townArea)
    {
        for (var column = townArea.Position.X + 3; column < townArea.End.X; column += TorchSpacing)
        {
            layout.TorchCells.Add(new Vector2I(column, townArea.Position.Y - 1));
        }
    }

    private static void FloodPools(ZoneLayout layout)
    {
        foreach (var cell in layout.Pools.SelectMany(ZoneLayout.EnumerateCells))
        {
            layout.Flood(cell);
        }
    }
}
