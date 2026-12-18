using Godot;

namespace ArpgBase.World;

public sealed class LiquidPlanner(
    ZoneLayout layout,
    IReadOnlyList<Vector2I> clearings,
    LiquidFeature liquid,
    Random random)
{
    private const int LakeKeepRadius = 4;
    private const int RiverKeepRadius = 3;
    private const int MinimumLakeOffset = 4;
    private const int MaximumLakeOffset = 8;
    private const int MinimumLakeRadius = 2;
    private const int MaximumLakeRadiusX = 5;
    private const int MaximumLakeRadiusY = 3;
    private const int RiverMargin = 8;
    private const int BridgeHalfWidth = 1;

    private static readonly Vector2I[] StepOffsets = [Vector2I.Up, Vector2I.Right, Vector2I.Down, Vector2I.Left];

    private readonly HashSet<Vector2I> _groundBeforeFlood = [];
    private readonly List<Vector2I> _connectedClearings = [];

    public void Flood()
    {
        RememberGround();
        for (var lakeIndex = 0; lakeIndex < liquid.LakeCount; lakeIndex++)
        {
            FloodLake();
        }

        for (var riverIndex = 0; riverIndex < liquid.RiverCount; riverIndex++)
        {
            FloodRiver(isHorizontal: riverIndex % 2 == 0);
        }

        BuildBridges();
    }

    private void RememberGround()
    {
        var everyCell = ZoneLayout.EnumerateCells(new Rect2I(0, 0, layout.Width, layout.Height));
        _groundBeforeFlood.UnionWith(everyCell.Where(layout.IsWalkable));
        var reachableCells = FindReachableCells();
        _connectedClearings.AddRange(clearings.Where(reachableCells.Contains));
    }

    private void FloodLake()
    {
        var clearing = clearings[random.Next(clearings.Count)];
        var angle = random.NextSingle() * Mathf.Tau;
        var distance = random.Next(MinimumLakeOffset, MaximumLakeOffset + 1);
        var center = clearing + (Vector2I)(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.7f) * distance).Round();
        var radius = new Vector2I(
            random.Next(MinimumLakeRadius, MaximumLakeRadiusX + 1),
            random.Next(MinimumLakeRadius, MaximumLakeRadiusY + 1));
        var area = new Rect2I(center - radius, radius * 2 + Vector2I.One);
        foreach (var cell in ZoneLayout.EnumerateCells(area).Where(cell => IsInsideEllipse(cell, center, radius)))
        {
            TryFlood(cell, LakeKeepRadius);
        }
    }

    private static bool IsInsideEllipse(Vector2I cell, Vector2I center, Vector2I radius)
    {
        var offset = (Vector2)(cell - center) / ((Vector2)radius + Vector2.One * 0.5f);
        return offset.LengthSquared() <= 1f;
    }

    private void FloodRiver(bool isHorizontal)
    {
        var length = isHorizontal ? layout.Width : layout.Height;
        var span = isHorizontal ? layout.Height : layout.Width;
        var across = random.Next(RiverMargin, span - RiverMargin);
        var drift = 0;
        for (var along = 0; along < length; along++)
        {
            drift = Math.Clamp(drift + random.Next(-1, 2), -1, 1);
            across = Math.Clamp(across + (random.Next(3) == 0 ? drift : 0), RiverMargin, span - RiverMargin);
            for (var width = 0; width < liquid.RiverWidth; width++)
            {
                var offset = across + width - liquid.RiverWidth / 2;
                TryFlood(isHorizontal ? new Vector2I(along, offset) : new Vector2I(offset, along), RiverKeepRadius);
            }
        }
    }

    private void TryFlood(Vector2I cell, int keepRadius)
    {
        if (!layout.IsWalkable(cell) || IsNearClearingCenter(cell, keepRadius))
        {
            return;
        }

        layout.Flood(cell);
    }

    private bool IsNearClearingCenter(Vector2I cell, int keepRadius)
    {
        return clearings.Any(clearing => clearing.DistanceTo(cell) <= keepRadius);
    }

    private void BuildBridges()
    {
        while (FindStrandedClearing() is { } strandedClearing)
        {
            var crossing = FindCrossing(strandedClearing, FindReachableCells()).ToList();
            if (crossing.Count == 0)
            {
                return;
            }

            crossing.Where(layout.IsLiquid).ToList().ForEach(DrainAround);
        }
    }

    private Vector2I? FindStrandedClearing()
    {
        var reachableCells = FindReachableCells();
        return _connectedClearings.Where(clearing => !reachableCells.Contains(clearing))
            .Select(clearing => (Vector2I?)clearing)
            .FirstOrDefault();
    }

    private HashSet<Vector2I> FindReachableCells()
    {
        var reachableCells = new HashSet<Vector2I> { clearings[0] };
        var frontier = new Queue<Vector2I>(reachableCells);
        while (frontier.Count > 0)
        {
            var cell = frontier.Dequeue();
            foreach (var neighbor in StepOffsets.Select(offset => cell + offset))
            {
                if (layout.IsWalkable(neighbor) && reachableCells.Add(neighbor))
                {
                    frontier.Enqueue(neighbor);
                }
            }
        }

        return reachableCells;
    }

    private IEnumerable<Vector2I> FindCrossing(Vector2I origin, HashSet<Vector2I> reachableCells)
    {
        var previousCells = new Dictionary<Vector2I, Vector2I> { [origin] = origin };
        var costs = new Dictionary<Vector2I, int> { [origin] = 0 };
        var frontier = new LinkedList<Vector2I>([origin]);
        while (frontier.Count > 0)
        {
            var cell = frontier.First!.Value;
            frontier.RemoveFirst();
            if (reachableCells.Contains(cell))
            {
                return TracePath(cell, previousCells);
            }

            foreach (var neighbor in StepOffsets.Select(offset => cell + offset).Where(_groundBeforeFlood.Contains))
            {
                var stepCost = layout.IsLiquid(neighbor) ? 1 : 0;
                var cost = costs[cell] + stepCost;
                if (costs.TryGetValue(neighbor, out var knownCost) && knownCost <= cost)
                {
                    continue;
                }

                costs[neighbor] = cost;
                previousCells[neighbor] = cell;
                if (stepCost == 0)
                {
                    frontier.AddFirst(neighbor);
                    continue;
                }

                frontier.AddLast(neighbor);
            }
        }

        return [];
    }

    private static List<Vector2I> TracePath(Vector2I end, Dictionary<Vector2I, Vector2I> previousCells)
    {
        var path = new List<Vector2I> { end };
        while (previousCells[path[^1]] != path[^1])
        {
            path.Add(previousCells[path[^1]]);
        }

        return path;
    }

    private void DrainAround(Vector2I cell)
    {
        var area = new Rect2I(cell - Vector2I.One * BridgeHalfWidth, Vector2I.One * (BridgeHalfWidth * 2 + 1));
        foreach (var bridgeCell in ZoneLayout.EnumerateCells(area).Where(layout.IsLiquid).ToList())
        {
            layout.Drain(bridgeCell);
        }
    }
}
