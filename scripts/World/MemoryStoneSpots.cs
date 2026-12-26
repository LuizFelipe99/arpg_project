using Godot;

namespace ArpgBase.World;

public static class MemoryStoneSpots
{
    private const float ExitClearance = 4f;

    public static Vector2I? Find(Zone zone)
    {
        var layout = zone.Layout;
        var usedCells = zone.Mechanics.Select(site => ZoneLayout.ToCell(site.Position)).ToHashSet();
        var candidates = layout.PackCells
            .Where(cell => layout.IsWalkable(cell) && !usedCells.Contains(cell))
            .Where(cell => layout.ExitCell is not { } exitCell || cell.DistanceTo(exitCell) > ExitClearance)
            .OrderByDescending(cell => cell.DistanceTo(layout.EntryCell))
            .ToList();
        return candidates.Count == 0 ? null : candidates[Random.Shared.Next((candidates.Count + 1) / 2)];
    }
}
