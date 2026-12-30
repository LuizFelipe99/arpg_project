using ArpgBase.Mobile;
using Godot;

namespace ArpgBase.Interface;

public sealed class WindowSpace(Viewport viewport, Control inventoryPanel, Control playerFrame, Control actionBar)
{
    private const float ScreenMargin = 12f;
    private const float WindowGap = 12f;
    private const float TrackerWidth = 254f;
    private const float PlayerFrameOverlap = 24f;

    public Rect2 FindScreen()
    {
        var screen = viewport.GetVisibleRect().Grow(-ScreenMargin);
        if (!inventoryPanel.Visible)
        {
            return screen;
        }

        var inventoryLeft = inventoryPanel.GetGlobalRect().Position.X - WindowGap;
        return screen with { End = new Vector2(Mathf.Min(screen.End.X, inventoryLeft), screen.End.Y) };
    }

    public Rect2 FindClearArea(WindowAlignment alignment)
    {
        var screen = FindScreen();
        if (MobilePlatform.IsActive)
        {
            return screen;
        }

        var bottom = Mathf.Min(screen.End.Y, actionBar.GetGlobalRect().Position.Y - WindowGap);
        if (alignment is WindowAlignment.Left or WindowAlignment.Fill)
        {
            return screen with { End = new Vector2(screen.End.X, bottom) };
        }

        var top = Mathf.Max(screen.Position.Y, playerFrame.GetGlobalRect().End.Y - PlayerFrameOverlap);
        var trackerLeft = viewport.GetVisibleRect().End.X - TrackerWidth - WindowGap;
        var right = Mathf.Min(screen.End.X, trackerLeft);
        return new Rect2(screen.Position.X, top, right - screen.Position.X, bottom - top);
    }
}
