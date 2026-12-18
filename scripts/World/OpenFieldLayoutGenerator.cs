using Godot;

namespace ArpgBase.World;

public sealed class OpenFieldLayoutGenerator(ZoneDefinition definition, Random random)
{
    private const int BorderThickness = 3;
    private const int MinimumClearingRadiusX = 7;
    private const int MaximumClearingRadiusX = 12;
    private const int MinimumClearingRadiusY = 5;
    private const int MaximumClearingRadiusY = 9;
    private const int MinimumClearingSpacing = 13;
    private const int ClearingPlacementAttempts = 800;
    private const int MinimumClearingCount = 4;
    private const int PathRadius = 2;
    private const int PathWobble = 3;
    private const int ExtraPathCount = 3;
    private const int SmoothingPasses = 2;
    private const int GroveAttemptsPerClearing = 3;
    private const int LandmarkClearance = 3;
    private const int TorchesPerClearing = 1;
    private const int SafeDistanceFromEntry = 18;
    private const int MinimumPackClearings = 3;

    private readonly ZoneLayout _layout = new(definition.Width, definition.Height);
    private readonly List<Vector2I> _clearings = [];

    private Rect2I Interior => new Rect2I(0, 0, _layout.Width, _layout.Height).Grow(-BorderThickness);

    public static ZoneLayout Generate(ZoneDefinition definition, Random random)
    {
        while (true)
        {
            var generator = new OpenFieldLayoutGenerator(definition, random);
            generator.PlaceClearings();
            if (generator._clearings.Count >= MinimumClearingCount)
            {
                return generator.CompleteLayout();
            }
        }
    }

    private ZoneLayout CompleteLayout()
    {
        ConnectClearings();
        RoughenEdges();
        SmoothEdges();
        PlaceGroves();
        FloodLiquid();
        KeepReachableGround();
        AssignLandmarks();
        PlaceTorches();
        return _layout;
    }

    private void PlaceClearings()
    {
        var interior = Interior;
        for (var attempt = 0; attempt < ClearingPlacementAttempts && _clearings.Count < definition.RoomCount; attempt++)
        {
            var radius = new Vector2I(
                random.Next(MinimumClearingRadiusX, MaximumClearingRadiusX + 1),
                random.Next(MinimumClearingRadiusY, MaximumClearingRadiusY + 1));
            var center = new Vector2I(
                random.Next(interior.Position.X + radius.X, interior.End.X - radius.X),
                random.Next(interior.Position.Y + radius.Y, interior.End.Y - radius.Y));
            if (_clearings.Any(clearing => clearing.DistanceTo(center) < MinimumClearingSpacing))
            {
                continue;
            }

            _clearings.Add(center);
            CarveEllipse(center, radius);
        }
    }

    private void CarveEllipse(Vector2I center, Vector2I radius)
    {
        foreach (var cell in ZoneLayout.EnumerateCells(new Rect2I(center - radius, radius * 2 + Vector2I.One)))
        {
            var offset = (Vector2)(cell - center) / radius;
            if (offset.LengthSquared() <= 1f && Interior.HasPoint(cell))
            {
                _layout.SetWalkable(cell, true);
            }
        }
    }

    private void ConnectClearings()
    {
        var connected = new List<Vector2I> { _clearings[0] };
        var pending = _clearings.Skip(1).ToList();
        while (pending.Count > 0)
        {
            var (origin, destination) = connected
                .SelectMany(connectedClearing => pending.Select(pendingClearing => (connectedClearing, pendingClearing)))
                .MinBy(pair => pair.connectedClearing.DistanceSquaredTo(pair.pendingClearing));
            CarvePath(origin, destination);
            connected.Add(destination);
            pending.Remove(destination);
        }

        for (var pathIndex = 0; pathIndex < ExtraPathCount; pathIndex++)
        {
            var origin = _clearings[random.Next(_clearings.Count)];
            var destination = _clearings
                .Where(clearing => clearing != origin)
                .OrderBy(clearing => clearing.DistanceSquaredTo(origin))
                .ElementAt(1);
            CarvePath(origin, destination);
        }
    }

    private void CarvePath(Vector2I origin, Vector2I destination)
    {
        var bend = (Vector2)(origin + destination) / 2f
            + new Vector2(random.Next(-PathWobble, PathWobble + 1), random.Next(-PathWobble, PathWobble + 1));
        var steps = Math.Max(1, (int)(origin.DistanceTo(destination) * 2f));
        for (var step = 0; step <= steps; step++)
        {
            var progress = (float)step / steps;
            var point = ((Vector2)origin).Lerp(bend, progress).Lerp(bend.Lerp(destination, progress), progress);
            CarveEllipse((Vector2I)point.Round(), new Vector2I(PathRadius, PathRadius));
        }
    }

    private void RoughenEdges()
    {
        var carvedCells = ZoneLayout.EnumerateCells(Interior)
            .Where(cell => !_layout.IsWalkable(cell) && CountWalkableNeighbors(cell) > 0)
            .Where(_ => random.NextSingle() < Math.Max(definition.Roughness, 0.35f))
            .ToList();
        carvedCells.ForEach(cell => _layout.SetWalkable(cell, true));
    }

    private void SmoothEdges()
    {
        for (var pass = 0; pass < SmoothingPasses; pass++)
        {
            var changes = ZoneLayout.EnumerateCells(Interior)
                .Select(cell => (cell, walkableNeighbors: CountWalkableNeighbors(cell)))
                .Where(entry => entry.walkableNeighbors >= 5 != _layout.IsWalkable(entry.cell) && entry.walkableNeighbors is >= 5 or <= 2)
                .ToList();
            changes.ForEach(entry => _layout.SetWalkable(entry.cell, entry.walkableNeighbors >= 5));
        }
    }

    private int CountWalkableNeighbors(Vector2I cell)
    {
        var count = 0;
        for (var y = -1; y <= 1; y++)
        {
            for (var x = -1; x <= 1; x++)
            {
                var isNeighbor = x != 0 || y != 0;
                count += isNeighbor && _layout.IsWalkable(cell + new Vector2I(x, y)) ? 1 : 0;
            }
        }

        return count;
    }

    private void PlaceGroves()
    {
        foreach (var clearing in _clearings)
        {
            for (var attempt = 0; attempt < GroveAttemptsPerClearing; attempt++)
            {
                var groveCell = clearing + new Vector2I(random.Next(-7, 8), random.Next(-5, 6));
                var isNearCenter = groveCell.DistanceTo(clearing) <= LandmarkClearance + 1;
                if (isNearCenter || CountWalkableNeighbors(groveCell) < 8)
                {
                    continue;
                }

                _layout.SetWalkable(groveCell, false);
                if (random.Next(2) == 0)
                {
                    _layout.SetWalkable(groveCell + Vector2I.Right, false);
                }
            }
        }
    }

    private void FloodLiquid()
    {
        if (definition.Liquid is not { } liquid)
        {
            return;
        }

        new LiquidPlanner(_layout, _clearings, liquid, random).Flood();
    }

    private void KeepReachableGround()
    {
        var flowField = new FlowField(_layout);
        flowField.Rebuild([_clearings[0]], _layout.Width * _layout.Height);
        var unreachableCells = ZoneLayout.EnumerateCells(new Rect2I(0, 0, _layout.Width, _layout.Height))
            .Where(cell => _layout.IsWalkable(cell) && flowField.GetDistance(cell) == FlowField.Unreachable)
            .ToList();
        unreachableCells.ForEach(cell => _layout.SetWalkable(cell, false));
        _clearings.RemoveAll(clearing => !_layout.IsWalkable(clearing));
    }

    private void AssignLandmarks()
    {
        var (entryCell, exitCell) = FindFarthestClearingPair();
        var flowField = new FlowField(_layout);
        flowField.Rebuild([entryCell], _layout.Width * _layout.Height);
        var waypointCell = _clearings.Where(clearing => clearing != entryCell).MinBy(flowField.GetDistance);
        _layout.EntryCell = entryCell;
        _layout.WaypointCell = waypointCell;
        _layout.ExitCell = exitCell;
        var distantClearings = _clearings
            .Where(clearing => clearing != waypointCell && flowField.GetDistance(clearing) >= SafeDistanceFromEntry)
            .ToList();
        var packClearings = distantClearings.Count >= MinimumPackClearings
            ? distantClearings
            : _clearings.Where(clearing => clearing != entryCell && clearing != waypointCell).ToList();
        PlacePacks(packClearings);
    }

    private (Vector2I Entry, Vector2I Exit) FindFarthestClearingPair()
    {
        var farthestPair = (_clearings[0], _clearings[^1]);
        var farthestDistance = -1;
        foreach (var origin in _clearings)
        {
            var flowField = new FlowField(_layout);
            flowField.Rebuild([origin], _layout.Width * _layout.Height);
            var destination = _clearings.MaxBy(flowField.GetDistance);
            var distance = flowField.GetDistance(destination);
            if (distance <= farthestDistance)
            {
                continue;
            }

            farthestDistance = distance;
            farthestPair = (origin, destination);
        }

        return random.Next(2) == 0 ? farthestPair : (farthestPair.Item2, farthestPair.Item1);
    }

    private void PlacePacks(IReadOnlyList<Vector2I> packClearings)
    {
        for (var packIndex = 0; packIndex < definition.PackCount; packIndex++)
        {
            var clearing = packClearings[packIndex % packClearings.Count];
            var candidates = ZoneLayout.EnumerateCells(new Rect2I(clearing - new Vector2I(6, 4), new Vector2I(13, 9)))
                .Where(cell => _layout.IsWalkable(cell) && CountWalkableNeighbors(cell) == 8)
                .ToList();
            _layout.PackCells.Add(candidates.Count == 0 ? clearing : candidates[random.Next(candidates.Count)]);
        }
    }

    private void PlaceTorches()
    {
        foreach (var clearing in _clearings)
        {
            var wallCells = ZoneLayout.EnumerateCells(new Rect2I(clearing - new Vector2I(12, 10), new Vector2I(25, 11)))
                .Where(_layout.IsWallFront)
                .OrderBy(_ => random.Next())
                .Take(TorchesPerClearing);
            _layout.TorchCells.AddRange(wallCells);
        }
    }
}
