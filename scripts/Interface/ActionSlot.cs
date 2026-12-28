using Godot;

namespace ArpgBase.Interface;

public readonly record struct ActionSlotState(string IconPath, float CooldownRatio, bool IsAvailable, string Caption);

public partial class ActionSlot : Control
{
    public const float SlotSize = 44f;
    public const int KeyFontSize = 11;

    private Func<ActionSlotState> _readState = null!;
    private bool _isPointerInside;
    private bool _isClickable;

    public event Action? PointerEntered;
    public event Action? PointerLeft;
    public event Action? Clicked;

    public string KeyName { get; private set; } = string.Empty;
    public ActionSlotState State { get; private set; }
    public bool UsesSmoothIcon { get; private set; }

    public void Initialize(string keyName, Func<ActionSlotState> readState, bool usesSmoothIcon)
    {
        KeyName = keyName;
        _readState = readState;
        UsesSmoothIcon = usesSmoothIcon;
        State = readState();
        CustomMinimumSize = new Vector2(SlotSize, SlotSize + KeyFontSize + 6f);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void EnableClicks()
    {
        _isClickable = true;
    }

    public bool RefreshState()
    {
        var state = _readState();
        if (state == State)
        {
            return false;
        }

        State = state;
        return true;
    }

    public override void _Process(double delta)
    {
        TrackPointer();
        LetHeldMousePassThrough();
    }

    public override void _GuiInput(InputEvent inputEvent)
    {
        if (inputEvent is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
        {
            return;
        }

        AcceptEvent();
        Clicked?.Invoke();
    }

    private void LetHeldMousePassThrough()
    {
        if (!_isClickable || _isPointerInside)
        {
            return;
        }

        MouseFilter = Input.GetMouseButtonMask() == 0 ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
    }

    private void TrackPointer()
    {
        var isPointerInside = GetGlobalRect().HasPoint(GetGlobalMousePosition())
            && GetViewport().GuiGetHoveredControl() is var hoveredControl
            && (hoveredControl is null || hoveredControl == this);
        if (isPointerInside == _isPointerInside)
        {
            return;
        }

        _isPointerInside = isPointerInside;
        (isPointerInside ? PointerEntered : PointerLeft)?.Invoke();
    }
}
