using Godot;

namespace ArpgBase.Interface;

public readonly record struct ActionSlotState(string IconPath, float CooldownRatio, bool IsAvailable, string Caption);

public partial class ActionSlot : Control
{
    public const float SlotSize = 48f;
    public const int KeyFontSize = 11;

    private Func<ActionSlotState> _readState = null!;
    private bool _isPointerInside;

    public event Action? PointerEntered;
    public event Action? PointerLeft;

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
    }

    private void TrackPointer()
    {
        var isPointerInside = GetGlobalRect().HasPoint(GetGlobalMousePosition())
            && GetViewport().GuiGetHoveredControl() is null;
        if (isPointerInside == _isPointerInside)
        {
            return;
        }

        _isPointerInside = isPointerInside;
        (isPointerInside ? PointerEntered : PointerLeft)?.Invoke();
    }
}
