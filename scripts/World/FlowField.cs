using Godot;

namespace ArpgBase.World;

public sealed class FlowField
{
    public const int Unreachable = int.MaxValue;

    private static readonly Vector2I[] StraightDirections =
        [Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right];

    private static readonly Vector2I[] DiagonalDirections = [new(1, 1), new(1, -1), new(-1, 1), new(-1, -1)];

    private readonly ZoneLayout _layout;
    private readonly int[] _distances;
    private readonly Vector2I[] _visitedCells;
    private int _visitedCount;

    public FlowField(ZoneLayout layout)
    {
        _layout = layout;
        _distances = new int[layout.Width * layout.Height];
        _visitedCells = new Vector2I[_distances.Length];
        Array.Fill(_distances, Unreachable);
    }

    public void Rebuild(IEnumerable<Vector2I> destinations, int maximumDistance)
    {
        ForgetVisitedCells();
        foreach (var destination in destinations)
        {
            Visit(destination, 0);
        }

        for (var visitedIndex = 0; visitedIndex < _visitedCount; visitedIndex++)
        {
            var cell = _visitedCells[visitedIndex];
            var nextDistance = _distances[ToIndex(cell)] + 1;
            if (nextDistance > maximumDistance)
            {
                return;
            }

            foreach (var direction in StraightDirections)
            {
                Visit(cell + direction, nextDistance);
            }
        }
    }

    public int GetDistance(Vector2I cell) => _layout.IsInside(cell) ? _distances[ToIndex(cell)] : Unreachable;

    public Vector2I GetNextCell(Vector2I cell)
    {
        var bestCell = cell;
        var bestDistance = GetDistance(cell);
        foreach (var direction in DiagonalDirections)
        {
            var isCornerBlocked = !_layout.IsWalkable(cell + new Vector2I(direction.X, 0))
                || !_layout.IsWalkable(cell + new Vector2I(0, direction.Y));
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

    private void ForgetVisitedCells()
    {
        for (var visitedIndex = 0; visitedIndex < _visitedCount; visitedIndex++)
        {
            _distances[ToIndex(_visitedCells[visitedIndex])] = Unreachable;
        }

        _visitedCount = 0;
    }

    private void Visit(Vector2I cell, int distance)
    {
        if (!_layout.IsWalkable(cell) || _distances[ToIndex(cell)] != Unreachable)
        {
            return;
        }

        _distances[ToIndex(cell)] = distance;
        _visitedCells[_visitedCount++] = cell;
    }

    private int ToIndex(Vector2I cell) => cell.Y * _layout.Width + cell.X;
}
