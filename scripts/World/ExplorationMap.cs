using Godot;

namespace ArpgBase.World;

public sealed class ExplorationMap
{
    private const int RevealRadius = 10;

    private static readonly Color FloorColor = new(0.62f, 0.6f, 0.72f, 0.75f);
    private static readonly Color WallColor = new(0.95f, 0.9f, 1f, 0.9f);

    private readonly ZoneLayout _layout;
    private readonly bool[,] _exploredCells;
    private readonly Image _image;
    private Vector2I? _lastRevealedCell;

    public ExplorationMap(ZoneLayout layout, bool isFullyRevealed)
    {
        _layout = layout;
        _exploredCells = new bool[layout.Width, layout.Height];
        _image = Image.CreateEmpty(layout.Width, layout.Height, false, Image.Format.Rgba8);
        if (isFullyRevealed)
        {
            RevealArea(new Rect2I(0, 0, layout.Width, layout.Height), _ => true);
        }

        Texture = ImageTexture.CreateFromImage(_image);
    }

    public ImageTexture Texture { get; }

    public bool IsExplored(Vector2I cell) => _layout.IsInside(cell) && _exploredCells[cell.X, cell.Y];

    public void RevealAround(Vector2 position)
    {
        var centerCell = ZoneLayout.ToCell(position);
        if (centerCell == _lastRevealedCell)
        {
            return;
        }

        _lastRevealedCell = centerCell;
        RevealArea(
            new Rect2I(centerCell, Vector2I.One).Grow(RevealRadius),
            cell => (cell - centerCell).LengthSquared() <= RevealRadius * RevealRadius);
        Texture.Update(_image);
    }

    private void RevealArea(Rect2I area, Func<Vector2I, bool> isInRange)
    {
        foreach (var cell in ZoneLayout.EnumerateCells(area))
        {
            if (!_layout.IsInside(cell) || IsExplored(cell) || !isInRange(cell))
            {
                continue;
            }

            _exploredCells[cell.X, cell.Y] = true;
            PaintCell(cell);
        }
    }

    private void PaintCell(Vector2I cell)
    {
        if (_layout.IsWalkable(cell))
        {
            _image.SetPixelv(cell, FloorColor);
            return;
        }

        var neighbors = ZoneLayout.EnumerateCells(new Rect2I(cell, Vector2I.One).Grow(1));
        if (neighbors.Any(_layout.IsWalkable))
        {
            _image.SetPixelv(cell, WallColor);
        }
    }
}
