using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using Godot;

namespace ArpgBase.Interface;

public partial class LeftClickMenu : PanelContainer
{
    private const float GapAboveSlot = 8f;
    private const int ChoiceSpacing = 6;
    private const int ChoiceFontSize = 12;
    private const int IconSize = 40;

    private static readonly Vector2 ChoiceSize = new(76f, 76f);
    private static readonly Color SelectedColor = InterfacePalette.Portal;
    private static readonly Color BackgroundColor = InterfacePalette.Night with { A = 0.96f };
    private static readonly Color BorderColor = InterfacePalette.Steel;

    private readonly Dictionary<LeftClickAction, Button> _choices = [];

    private Control _slot = null!;

    public void Initialize(Control slot)
    {
        _slot = slot;
        TopLevel = true;
        Visible = false;
        AddThemeStyleboxOverride("panel", CreateFrame(BackgroundColor, BorderColor, ChoiceSpacing));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", ChoiceSpacing);
        row.AddChild(CreateChoice(LeftClickAction.Attack, Localize("Atacar")));
        row.AddChild(CreateChoice(LeftClickAction.Move, Localize("Andar")));
        AddChild(row);
    }

    public void Toggle(Texture2D attackIcon, Texture2D moveIcon)
    {
        if (Visible)
        {
            Hide();
            return;
        }

        _choices[LeftClickAction.Attack].Icon = attackIcon;
        _choices[LeftClickAction.Move].Icon = moveIcon;
        foreach (var (action, choice) in _choices)
        {
            choice.SetPressedNoSignal(action == GameSettings.LeftClickAction);
        }

        Show();
        ResetSize();
        var slotArea = _slot.GetGlobalRect();
        GlobalPosition = new Vector2(
            slotArea.GetCenter().X - Size.X / 2f, slotArea.Position.Y - Size.Y - GapAboveSlot).Round();
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (!Visible)
        {
            return;
        }

        if (inputEvent.IsActionPressed("close_windows"))
        {
            Hide();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (inputEvent is InputEventMouseButton { Pressed: true } && !IsPointerNear())
        {
            Hide();
        }
    }

    private bool IsPointerNear()
    {
        var pointer = GetGlobalMousePosition();
        return GetGlobalRect().HasPoint(pointer) || _slot.GetGlobalRect().HasPoint(pointer);
    }

    private Button CreateChoice(LeftClickAction action, string name)
    {
        var choice = new Button
        {
            Text = name,
            ToggleMode = true,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = ChoiceSize,
            IconAlignment = HorizontalAlignment.Center,
            VerticalIconAlignment = VerticalAlignment.Top,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps
        };
        choice.AddThemeConstantOverride("icon_max_width", IconSize);
        choice.AddThemeFontSizeOverride("font_size", ChoiceFontSize);
        choice.AddThemeStyleboxOverride("pressed", CreateFrame(BackgroundColor, SelectedColor, ChoiceSpacing));
        choice.AddThemeStyleboxOverride("hover_pressed", CreateFrame(BackgroundColor, SelectedColor, ChoiceSpacing));
        choice.AddThemeColorOverride("font_pressed_color", SelectedColor);
        choice.AddThemeColorOverride("font_hover_pressed_color", SelectedColor);
        choice.Pressed += () => Choose(action);
        _choices[action] = choice;
        return choice;
    }

    private void Choose(LeftClickAction action)
    {
        GameSettings.ChangeLeftClickAction(action);
        Hide();
    }

    private static StyleBoxFlat CreateFrame(Color background, Color border, int margin)
    {
        var frame = new StyleBoxFlat { BgColor = background, BorderColor = border };
        frame.SetBorderWidthAll(2);
        frame.SetContentMarginAll(margin);
        return frame;
    }
}
