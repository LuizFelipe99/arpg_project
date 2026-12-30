using Godot;

namespace ArpgBase.Interface;

public partial class ClickEffect : CanvasLayer
{
    private const int TopLayer = 120;

    private static readonly HashSet<MouseButton> ClickButtons = [MouseButton.Left, MouseButton.Right];

    private bool _isPressed;

    public event Action? Pressed;
    public event Action? Released;

    public override void _Ready()
    {
        Layer = TopLayer;
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (inputEvent is not InputEventMouseButton click || !ClickButtons.Contains(click.ButtonIndex))
        {
            return;
        }

        if (!click.Pressed)
        {
            Release();
            return;
        }

        _isPressed = true;
        Pressed?.Invoke();
        if (MouseCursor.Worn.ClickColorHex is { } colorHex)
        {
            AddChild(new ClickSpark(new Color(colorHex)) { Position = click.Position });
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut)
        {
            Release();
        }
    }

    private void Release()
    {
        if (!_isPressed || ClickButtons.Any(Input.IsMouseButtonPressed))
        {
            return;
        }

        _isPressed = false;
        Released?.Invoke();
    }
}
