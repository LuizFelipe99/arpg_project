using Godot;

namespace ArpgBase.Interface;

public sealed class WindowLayout
{
    private const float ScreenMargin = 8f;
    private const float InventoryGap = 8f;
    private const float MaximumFillWidth = 980f;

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
        window.MinimumSizeChanged += () => RequestPlacement(window);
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
        var screenArea = _viewport.GetVisibleRect().Grow(-ScreenMargin);
        var freeArea = FindFreeArea(screenArea);
        if (_alignments[window] == WindowAlignment.Fill)
        {
            window.Size = new Vector2(Mathf.Min(freeArea.Size.X, MaximumFillWidth), screenArea.Size.Y);
        }

        ShrinkToContent(window, screenArea.Size);
        var windowSize = window.Size;
        if (!window.IsVisibleInTree() || windowSize.X <= 0f || windowSize.Y <= 0f)
        {
            return;
        }

        var preferredX = AlignHorizontally(freeArea, windowSize.X, _alignments[window]);
        var preferredY = screenArea.Position.Y + (screenArea.Size.Y - windowSize.Y) * 0.5f;
        window.Scale = Vector2.One;
        window.Position = new Vector2(
            ClampInside(preferredX, screenArea.Position.X, screenArea.End.X, windowSize.X),
            ClampInside(preferredY, screenArea.Position.Y, screenArea.End.Y, windowSize.Y));
    }

    private static void ShrinkToContent(Control window, Vector2 availableSize)
    {
        if (window.Size.X <= availableSize.X && window.Size.Y <= availableSize.Y)
        {
            return;
        }

        window.ResetSize();
    }

    private static float ClampInside(float preferred, float start, float end, float length)
    {
        return Mathf.Max(start, Mathf.Min(preferred, end - length));
    }

    private Rect2 FindFreeArea(Rect2 screenArea)
    {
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
