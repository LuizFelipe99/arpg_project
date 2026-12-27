using Godot;

namespace ArpgBase.World;

public partial class SceneryCuller : Node
{
    private const float CellSize = 512f;
    private const float ScreenMargin = 320f;

    private readonly Dictionary<Vector2I, List<PlantedProp>> _pendingPropsByCell = [];
    private readonly Dictionary<Vector2I, List<Sprite2D>> _spritesByCell = [];
    private Node2D _standingProps = null!;
    private Func<PlantedProp, Sprite2D> _createSprite = null!;
    private Rect2I _visibleCells;

    public void Initialize(IEnumerable<PlantedProp> props, Node2D standingProps, Func<PlantedProp, Sprite2D> createSprite)
    {
        _standingProps = standingProps;
        _createSprite = createSprite;
        foreach (var prop in props)
        {
            var cell = ToCell(prop.Position);
            if (!_pendingPropsByCell.TryGetValue(cell, out var cellProps))
            {
                cellProps = [];
                _pendingPropsByCell[cell] = cellProps;
            }

            cellProps.Add(prop);
        }
    }

    public override void _Process(double delta)
    {
        var visibleCells = FindVisibleCells();
        if (visibleCells == _visibleCells)
        {
            return;
        }

        SetCellsVisible(_visibleCells, visibleCells, false);
        SetCellsVisible(visibleCells, _visibleCells, true);
        _visibleCells = visibleCells;
    }

    private void SetCellsVisible(Rect2I cells, Rect2I excludedCells, bool isVisible)
    {
        for (var row = cells.Position.Y; row < cells.End.Y; row++)
        {
            for (var column = cells.Position.X; column < cells.End.X; column++)
            {
                var cell = new Vector2I(column, row);
                if (excludedCells.HasPoint(cell))
                {
                    continue;
                }

                SetCellVisible(cell, isVisible);
            }
        }
    }

    private void SetCellVisible(Vector2I cell, bool isVisible)
    {
        if (_spritesByCell.TryGetValue(cell, out var sprites))
        {
            sprites.ForEach(sprite => sprite.Visible = isVisible);
            return;
        }

        if (!isVisible || !_pendingPropsByCell.Remove(cell, out var props))
        {
            return;
        }

        var createdSprites = props.Select(_createSprite).ToList();
        createdSprites.ForEach(sprite => _standingProps.AddChild(sprite));
        _spritesByCell[cell] = createdSprites;
    }

    private Rect2I FindVisibleCells()
    {
        var screenToWorld = GetViewport().GetCanvasTransform().AffineInverse();
        var visibleArea = (screenToWorld * GetViewport().GetVisibleRect()).Grow(ScreenMargin);
        var firstCell = ToCell(visibleArea.Position);
        var lastCell = ToCell(visibleArea.End);
        return new Rect2I(firstCell, lastCell - firstCell + Vector2I.One);
    }

    private static Vector2I ToCell(Vector2 position)
    {
        return (Vector2I)(position / CellSize).Floor();
    }
}
