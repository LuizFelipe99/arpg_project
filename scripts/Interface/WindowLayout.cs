using Godot;

namespace ArpgBase.Interface;

public sealed class WindowLayout
{
    private const float MaximumScale = InterfaceScale.LargestWindowScale;
    private const ulong SettlingFrames = 6;
    private const float MaximumMarketWidth = 980f;
    private const float MaximumWideWidth = 1240f;

    private readonly Viewport _viewport;
    private readonly WindowSpace _space;
    private readonly Dictionary<Control, WindowAlignment> _alignments = [];
    private readonly Dictionary<Control, float> _scales = [];
    private readonly Dictionary<Control, ulong> _settledFrames = [];

    public WindowLayout(Viewport viewport, WindowSpace space, Control inventoryPanel)
    {
        _viewport = viewport;
        _space = space;
        viewport.SizeChanged += RearrangeAll;
        inventoryPanel.VisibilityChanged += RearrangeAll;
        inventoryPanel.Resized += RearrangeAll;
    }

    public void Add(Control window, WindowAlignment alignment)
    {
        _alignments[window] = alignment;
        window.VisibilityChanged += () => Rearrange(window);
        window.Resized += () => RequestPlacement(window);
        window.MinimumSizeChanged += () => RequestPlacement(window);
    }

    private void RearrangeAll()
    {
        foreach (var window in _alignments.Keys)
        {
            Rearrange(window);
        }
    }

    private void Rearrange(Control window)
    {
        _settledFrames[window] = Engine.GetProcessFrames() + SettlingFrames;
        RequestPlacement(window);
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
        if (!window.IsVisibleInTree())
        {
            return;
        }

        var alignment = _alignments[window];
        var neededSize = window.GetCombinedMinimumSize();
        var area = ChooseArea(alignment, neededSize);
        var scale = ChooseScale(window, area, neededSize);
        window.Scale = Vector2.One * scale;
        FitContent(window, alignment, area.Size / scale);
        var shownSize = window.Size * scale;
        var preferredPosition = area.Position + (area.Size - shownSize) * FindPivot(alignment);
        window.Position = KeepOnScreen(preferredPosition, shownSize);
    }

    private Rect2 ChooseArea(WindowAlignment alignment, Vector2 neededSize)
    {
        var clearArea = _space.FindClearArea(alignment);
        return FindScale(clearArea, neededSize) >= 1f ? clearArea : _space.FindScreen();
    }

    private float ChooseScale(Control window, Rect2 area, Vector2 neededSize)
    {
        var scale = Mathf.Clamp(FindScale(area, neededSize), 1f, MaximumScale);
        var highestScale = IsSettling(window) ? MaximumScale : _scales.GetValueOrDefault(window, MaximumScale);
        return _scales[window] = Mathf.Min(scale, highestScale);
    }

    private bool IsSettling(Control window) => Engine.GetProcessFrames() <= _settledFrames.GetValueOrDefault(window);

    private static float FindScale(Rect2 area, Vector2 neededSize)
    {
        var ratio = area.Size / neededSize.Max(Vector2.One);
        return Mathf.Min(ratio.X, ratio.Y);
    }

    private void FitContent(Control window, WindowAlignment alignment, Vector2 availableSize)
    {
        switch (alignment)
        {
            case WindowAlignment.Fill:
                window.Size = new Vector2(Mathf.Min(availableSize.X, MaximumMarketWidth), availableSize.Y);
                return;
            case WindowAlignment.Wide:
                window.Size = new Vector2(Mathf.Min(availableSize.X, MaximumWideWidth), 0f);
                return;
            default:
                ShrinkToContent(window, availableSize);
                return;
        }
    }

    private void ShrinkToContent(Control window, Vector2 availableSize)
    {
        if (!IsSettling(window) && window.Size.X <= availableSize.X && window.Size.Y <= availableSize.Y)
        {
            return;
        }

        window.ResetSize();
    }

    private static Vector2 FindPivot(WindowAlignment alignment)
    {
        return alignment is WindowAlignment.Center or WindowAlignment.Wide ? Vector2.One * 0.5f : Vector2.Down * 0.5f;
    }

    private Vector2 KeepOnScreen(Vector2 position, Vector2 shownSize)
    {
        var screen = _viewport.GetVisibleRect();
        return position.Clamp(screen.Position, (screen.End - shownSize).Max(screen.Position));
    }
}
