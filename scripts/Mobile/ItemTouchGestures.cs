using ArpgBase.Interface;
using Godot;

namespace ArpgBase.Mobile;

public sealed record TouchChoice(string Title, Action Choose);

public partial class ItemTouchGestures : Node
{
    private const double LongPressSeconds = 0.45d;
    private const float MaximumSlip = 14f;
    private const int MenuFontSize = 20;
    private const int MenuItemSpacing = 16;

    private readonly PopupMenu _menu = new();

    private ItemSlotButton _slot = null!;
    private Vector2 _pressPosition;
    private double _heldSeconds;
    private bool _isHeld;
    private IReadOnlyList<TouchChoice> _choices = [];

    public void Initialize(ItemSlotButton slot)
    {
        _slot = slot;
        slot.MouseFilter = Control.MouseFilterEnum.Pass;
        slot.GuiInput += Follow;
        slot.AddChild(this);
        _menu.AddThemeFontSizeOverride("font_size", MenuFontSize);
        _menu.AddThemeConstantOverride("v_separation", MenuItemSpacing);
        _menu.IndexPressed += index => Callable.From(_choices[(int)index].Choose).CallDeferred();
        AddChild(_menu);
        SetProcess(false);
    }

    public override void _Process(double delta)
    {
        _heldSeconds += delta;
        if (_heldSeconds < LongPressSeconds)
        {
            return;
        }

        StopHolding();
        OpenMenu();
    }

    private void Follow(InputEvent inputEvent)
    {
        switch (inputEvent)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press:
                StartHolding(press.Position);
                return;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } when _isHeld:
                StopHolding();
                Tap();
                return;
            case InputEventMouseMotion motion when _isHeld && motion.Position.DistanceTo(_pressPosition) > MaximumSlip:
                StopHolding();
                return;
        }
    }

    private void StartHolding(Vector2 position)
    {
        _pressPosition = position;
        _heldSeconds = 0d;
        _isHeld = true;
        SetProcess(true);
    }

    private void StopHolding()
    {
        _isHeld = false;
        SetProcess(false);
    }

    private void Tap()
    {
        if (_slot.Item is not { } item || !TouchInspection.Confirms(item.Id))
        {
            return;
        }

        TouchInspection.Clear();
        _slot.Activate();
    }

    private void OpenMenu()
    {
        _choices = _slot.ListTouchChoices();
        if (_choices.Count == 0)
        {
            return;
        }

        _menu.Clear();
        foreach (var choice in _choices)
        {
            _menu.AddItem(choice.Title);
        }

        var area = _slot.GetScreenTransform() * new Rect2(Vector2.Zero, _slot.Size);
        _menu.Popup(new Rect2I((Vector2I)new Vector2(area.Position.X, area.End.Y), Vector2I.Zero));
    }
}
