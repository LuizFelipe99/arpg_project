using ArpgBase.Core;
using Godot;

namespace ArpgBase.World;

public readonly record struct PlantedProp(SceneryProp Prop, Vector2 Position, bool IsMirrored);

public sealed class SceneryPlanter(ZoneLayout layout, SceneryDefinition scenery, Random random)
{
    private const int TreeSpacing = 2;
    private const int TreeHeightInCells = 4;
    private const int CanopyRadiusInCells = 1;
    private const float FillerBushChance = 0.45f;
    private const float MaximumJitter = 9f;

    private static readonly Vector2I[] NeighborOffsets =
        [Vector2I.Up, Vector2I.Right, Vector2I.Down, Vector2I.Left];

    private readonly HashSet<Vector2I> _torchCells = [.. layout.TorchCells];

    public IEnumerable<PlantedProp> PlantStandingProps(Rect2I area)
    {
        foreach (var cell in ZoneLayout.EnumerateCells(area).Where(layout.IsWild))
        {
            if (SelectStandingProps(cell) is { Count: > 0 } options)
            {
                yield return Plant(cell, options);
            }
        }
    }

    public IEnumerable<PlantedProp> PlantDetails(Rect2I area)
    {
        return ZoneLayout.EnumerateCells(area)
            .Where(cell => layout.IsWalkable(cell) && !layout.PavedCells.Contains(cell))
            .Where(_ => random.NextSingle() < scenery.DetailChance)
            .Select(cell => Plant(cell, scenery.Details));
    }

    private IReadOnlyList<SceneryProp> SelectStandingProps(Vector2I cell)
    {
        if (_torchCells.Contains(cell))
        {
            return [];
        }

        var walkableNeighborCount = CountWalkableNeighbors(cell);
        if (walkableNeighborCount == NeighborOffsets.Length)
        {
            return scenery.Boulders;
        }

        if (IsTreeSpot(cell) && !HidesFloor(cell))
        {
            return scenery.Trees;
        }

        return walkableNeighborCount > 0 || random.NextSingle() < FillerBushChance ? scenery.Bushes : [];
    }

    private int CountWalkableNeighbors(Vector2I cell)
    {
        var walkableNeighborCount = 0;
        foreach (var offset in NeighborOffsets)
        {
            walkableNeighborCount += layout.IsWalkable(cell + offset) ? 1 : 0;
        }

        return walkableNeighborCount;
    }

    private static bool IsTreeSpot(Vector2I cell)
    {
        var rowShift = Mathf.PosMod(cell.Y, TreeSpacing);
        return Mathf.PosMod(cell.X + rowShift, TreeSpacing) == 0;
    }

    private bool HidesFloor(Vector2I cell)
    {
        for (var row = cell.Y - TreeHeightInCells; row < cell.Y; row++)
        {
            for (var column = cell.X - CanopyRadiusInCells; column <= cell.X + CanopyRadiusInCells; column++)
            {
                if (layout.IsWalkable(new Vector2I(column, row)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private PlantedProp Plant(Vector2I cell, IReadOnlyList<SceneryProp> options)
    {
        var jitter = new Vector2(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f) * 2f * MaximumJitter;
        return new PlantedProp(
            random.PickWeighted(options, option => option.Weight),
            (ZoneLayout.ToPosition(cell) + jitter).Round(),
            random.Next(2) == 0);
    }
}
