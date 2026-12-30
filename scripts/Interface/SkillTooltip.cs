using ArpgBase.Interface.Theming;
using ArpgBase.Mobile;
using Godot;

namespace ArpgBase.Interface;

public partial class SkillTooltip : TooltipCard
{
    private const float AnchorDistance = 10f;
    private const float ScreenMargin = 8f;
    private const float BottomBarHeight = 40f;

    private static readonly Color BorderColor = InterfacePalette.Portal;

    private Control? _anchor;
    private Func<string>? _describe;
    private string _displayedText = string.Empty;

    public void Track(Control anchor, Func<string> describe)
    {
        _anchor = anchor;
        _describe = describe;
    }

    public void Release(Control anchor)
    {
        if (_anchor != anchor || MobilePlatform.IsActive)
        {
            return;
        }

        _anchor = null;
    }

    public override void _Input(InputEvent inputEvent)
    {
        ForgetRemovedAnchor();
        if (!MobilePlatform.IsActive || _anchor is null || inputEvent is not InputEventMouseButton { Pressed: true } press)
        {
            return;
        }

        if (!_anchor.GetGlobalRect().HasPoint(press.Position))
        {
            _anchor = null;
        }
    }

    public override void _Process(double delta)
    {
        ForgetRemovedAnchor();
        Visible = _anchor is not null && _anchor.IsVisibleInTree();
        if (!Visible)
        {
            return;
        }

        var text = _describe!();
        if (text != _displayedText)
        {
            _displayedText = text;
            Display(string.Empty, text, BorderColor);
        }

        ResetSize();
        PlaceBeside(_anchor!.GetGlobalRect());
    }

    private void ForgetRemovedAnchor()
    {
        if (_anchor is null || (IsInstanceValid(_anchor) && _anchor.IsInsideTree()))
        {
            return;
        }

        _anchor = null;
    }

    private void PlaceBeside(Rect2 anchorArea)
    {
        var screenSize = GetViewportRect().Size;
        GlobalPosition = anchorArea.End.Y > screenSize.Y - BottomBarHeight
            ? new Vector2(anchorArea.Position.X, anchorArea.Position.Y - Size.Y - AnchorDistance)
            : new Vector2(
                FindHorizontalPosition(anchorArea, screenSize.X),
                Mathf.Clamp(anchorArea.Position.Y, ScreenMargin, screenSize.Y - Size.Y - ScreenMargin));
    }

    private float FindHorizontalPosition(Rect2 anchorArea, float screenWidth)
    {
        var rightPosition = anchorArea.End.X + AnchorDistance;
        var hasRoomOnRight = rightPosition + Size.X <= screenWidth - ScreenMargin;
        return hasRoomOnRight ? rightPosition : anchorArea.Position.X - Size.X - AnchorDistance;
    }
}
