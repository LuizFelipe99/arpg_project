using Godot;

namespace ArpgBase.World;

public sealed class ZoneLayout(int width, int height)
{
    public const int CellSize = 48;

    private const float ClearPathSampleDistance = 16f;

    private readonly bool[,] _walkableCells = new bool[width, height];

    public int Width => width;
    public int Height => height;
    public Rect2 Bounds { get; } = new(0f, 0f, width * CellSize, height * CellSize);
    public Vector2I EntryCell { get; set; }
    public Vector2I? WaypointCell { get; set; }
    public Vector2I? ExitCell { get; set; }
    public Vector2I? FountainCell { get; set; }
    public Vector2I? WorkbenchCell { get; set; }
    public Vector2I? RiftCell { get; set; }
    public Vector2I? StashCell { get; set; }
    public Vector2I? MerchantCell { get; set; }
    public Vector2I? HunterCell { get; set; }
    public Vector2I? MarketCell { get; set; }
    public Vector2I? TrainingCell { get; set; }
    public HashSet<Vector2I> PavedCells { get; } = [];
    public HashSet<Vector2I> HiddenBlockedCells { get; } = [];
    public HashSet<Vector2I> LiquidCells { get; } = [];
    public List<Vector2I> TorchCells { get; } = [];
    public List<Vector2I> PackCells { get; } = [];
    public List<Vector2I> CrystalCells { get; } = [];
    public HashSet<Vector2I> PillarCells { get; } = [];
    public List<Rect2I> Houses { get; } = [];
    public List<Rect2I> Pools { get; } = [];
    public List<Vector2I> TrainingGroupCells { get; } = [];

    public static Vector2I ToCell(Vector2 position) => (Vector2I)(position / CellSize).Floor();

    public static Vector2 ToPosition(Vector2I cell) => ((Vector2)cell + Vector2.One / 2f) * CellSize;

    public bool IsInside(Vector2I cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < width && cell.Y < height;

    public bool IsWalkable(Vector2I cell) => IsInside(cell) && _walkableCells[cell.X, cell.Y];

    public bool IsOpenAround(Vector2I cell)
    {
        for (var column = cell.X - 1; column <= cell.X + 1; column++)
        {
            for (var row = cell.Y - 1; row <= cell.Y + 1; row++)
            {
                if (!IsWalkable(new Vector2I(column, row)))
                {
                    return false;
                }
            }
        }

        return true;
    }

    public bool IsWallFront(Vector2I cell) => !IsWalkable(cell) && IsWalkable(cell + Vector2I.Down);

    public void SetWalkable(Vector2I cell, bool isWalkable)
    {
        _walkableCells[cell.X, cell.Y] = isWalkable;
    }

    public bool IsWild(Vector2I cell)
    {
        return !IsWalkable(cell) && !HiddenBlockedCells.Contains(cell) && !IsLiquid(cell);
    }

    public bool IsLiquid(Vector2I cell) => LiquidCells.Contains(cell);

    public void Flood(Vector2I cell)
    {
        SetWalkable(cell, false);
        HiddenBlockedCells.Remove(cell);
        LiquidCells.Add(cell);
    }

    public void Drain(Vector2I cell)
    {
        LiquidCells.Remove(cell);
        SetWalkable(cell, true);
    }

    public void Carve(Rect2I area)
    {
        foreach (var cell in EnumerateCells(area))
        {
            SetWalkable(cell, true);
        }
    }

    public bool HasClearPath(Vector2 origin, Vector2 destination, float clearance)
    {
        var offset = destination - origin;
        var sampleCount = Mathf.CeilToInt(offset.Length() / ClearPathSampleDistance);
        var sideOffset = offset.Normalized().Orthogonal() * clearance;
        for (var sampleIndex = 1; sampleIndex <= sampleCount; sampleIndex++)
        {
            var samplePosition = origin + offset * sampleIndex / sampleCount;
            if (!IsWalkable(ToCell(samplePosition + sideOffset)) || !IsWalkable(ToCell(samplePosition - sideOffset)))
            {
                return false;
            }
        }

        return true;
    }

    public static IEnumerable<Vector2I> EnumerateCells(Rect2I area)
    {
        for (var column = area.Position.X; column < area.End.X; column++)
        {
            for (var row = area.Position.Y; row < area.End.Y; row++)
            {
                yield return new Vector2I(column, row);
            }
        }
    }
}
