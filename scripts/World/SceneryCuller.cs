using Godot;

namespace ArpgBase.World;

public partial class SceneryCuller : Node
{
    private const float CellSize = 512f;
    private const float ScreenMargin = 320f;

    private readonly Dictionary<Vector2I, List<CanvasItem>> _propsByCell = [];
    private Rect2I _visibleCells;

    public void Track(IEnumerable<Node2D> props)
    {
        foreach (var prop in props)
        {
            var cell = ToCell(prop.Position);
            if (!_propsByCell.TryGetValue(cell, out var cellProps))
            {
                cellProps = [];
                _propsByCell[cell] = cellProps;
            }

            prop.Visible = false;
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
                if (excludedCells.HasPoint(cell) || !_propsByCell.TryGetValue(cell, out var cellProps))
                {
                    continue;
                }

                foreach (var prop in cellProps)
                {
                    prop.Visible = isVisible;
                }
            }
        }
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
