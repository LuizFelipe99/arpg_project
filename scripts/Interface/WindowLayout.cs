using Godot;

namespace ArpgBase.Interface;

public sealed class WindowLayout
{
    private const float ScreenMargin = 8f;
    private const float InventoryGap = 8f;

    private readonly Viewport _viewport;
    private readonly Control _inventoryPanel;
    private readonly Dictionary<Control, WindowAlignment> _alignments = [];

    public WindowLayout(Viewport viewport, Control inventoryPanel)
    {
        _viewport = viewport;
        _inventoryPanel = inventoryPanel;
        viewport.SizeChanged += RequestPlacementOfAll;
        inventoryPanel.VisibilityChanged += RequestPlacementOfAll;
        inventoryPanel.Resized += RequestPlacementOfAll;
    }

    public void Add(Control window, WindowAlignment alignment)
    {
        _alignments[window] = alignment;
        window.VisibilityChanged += () => RequestPlacement(window);
        window.Resized += () => RequestPlacement(window);
    }

    private void RequestPlacementOfAll()
    {
        foreach (var window in _alignments.Keys)
        {
            RequestPlacement(window);
        }
    }

    private void RequestPlacement(Control window)
    {
        if (!window.Visible)
        {
            return;
        }

        Callable.From(() => Place(window)).CallDeferred();
    }

    private void Place(Control window)
    {
        var windowSize = window.Size;
        if (!window.IsVisibleInTree() || windowSize.X <= 0f || windowSize.Y <= 0f)
        {
            return;
        }

        var freeArea = FindFreeArea();
        var fitScale = Mathf.Min(1f, Mathf.Min(freeArea.Size.X / windowSize.X, freeArea.Size.Y / windowSize.Y));
        var shownSize = windowSize * fitScale;
        window.Scale = Vector2.One * fitScale;
        window.Position = new Vector2(
            AlignHorizontally(freeArea, shownSize.X, _alignments[window]),
            freeArea.Position.Y + (freeArea.Size.Y - shownSize.Y) * 0.5f);
    }

    private Rect2 FindFreeArea()
    {
        var screenArea = _viewport.GetVisibleRect().Grow(-ScreenMargin);
        if (!_inventoryPanel.Visible)
        {
            return screenArea;
        }

        var freeRight = Mathf.Min(screenArea.End.X, _inventoryPanel.GetGlobalRect().Position.X - InventoryGap);
        return new Rect2(screenArea.Position, new Vector2(freeRight - screenArea.Position.X, screenArea.Size.Y));
    }

    private static float AlignHorizontally(Rect2 freeArea, float shownWidth, WindowAlignment alignment)
    {
        return alignment == WindowAlignment.Center
            ? freeArea.Position.X + Mathf.Max(0f, freeArea.Size.X - shownWidth) * 0.5f
            : freeArea.Position.X;
    }
}
