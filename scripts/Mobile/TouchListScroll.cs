using Godot;

namespace ArpgBase.Mobile;

public sealed class TouchListScroll(ItemList list)
{
    private const float DragThreshold = 12f;

    private float _draggedDistance;

    public bool IsDragging => _draggedDistance >= DragThreshold;

    public void Begin() => _draggedDistance = 0f;

    public void Follow(InputEventMouseMotion motion)
    {
        if (!MobilePlatform.IsActive || (motion.ButtonMask & MouseButtonMask.Left) == 0)
        {
            return;
        }

        _draggedDistance += Mathf.Abs(motion.Relative.Y);
        list.GetVScrollBar().Value -= motion.Relative.Y;
    }
}
