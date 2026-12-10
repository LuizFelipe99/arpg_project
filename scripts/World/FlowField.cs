using Godot;

namespace ArpgBase.World;

public sealed class FlowField(ZoneLayout layout)
{
    public const int Unreachable = int.MaxValue;

    private static readonly Vector2I[] StraightDirections =
        [Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right];

    private static readonly Vector2I[] DiagonalDirections = [new(1, 1), new(1, -1), new(-1, 1), new(-1, -1)];

    private readonly Dictionary<Vector2I, int> _distances = [];
    private readonly Queue<Vector2I> _pendingCells = [];

    public void Rebuild(IEnumerable<Vector2I> destinations, int maximumDistance)
    {
        _distances.Clear();
        _pendingCells.Clear();
        foreach (var destination in destinations)
        {
            Visit(destination, 0);
        }

        while (_pendingCells.TryDequeue(out var cell))
        {
            var nextDistance = _distances[cell] + 1;
            if (nextDistance > maximumDistance)
            {
                continue;
            }

            foreach (var direction in StraightDirections)
            {
                Visit(cell + direction, nextDistance);
            }
        }
    }

    public int GetDistance(Vector2I cell) => _distances.GetValueOrDefault(cell, Unreachable);

    public Vector2I GetNextCell(Vector2I cell)
    {
        var bestCell = cell;
        var bestDistance = GetDistance(cell);
        foreach (var direction in DiagonalDirections)
        {
            var isCornerBlocked = !layout.IsWalkable(cell + new Vector2I(direction.X, 0))
                || !layout.IsWalkable(cell + new Vector2I(0, direction.Y));
            if (isCornerBlocked || GetDistance(cell + direction) >= bestDistance)
            {
                continue;
            }

            bestCell = cell + direction;
            bestDistance = GetDistance(bestCell);
        }

        foreach (var direction in StraightDirections)
        {
            if (GetDistance(cell + direction) >= bestDistance)
            {
                continue;
            }

            bestCell = cell + direction;
            bestDistance = GetDistance(bestCell);
        }

        return bestCell;
    }

    private void Visit(Vector2I cell, int distance)
    {
        if (!layout.IsWalkable(cell) || !_distances.TryAdd(cell, distance))
        {
            return;
        }

        _pendingCells.Enqueue(cell);
    }
}
