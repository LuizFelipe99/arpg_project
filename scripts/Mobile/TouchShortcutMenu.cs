using Godot;

namespace ArpgBase.Mobile;

public partial class TouchShortcutMenu : PanelContainer
{
    private const int ColumnCount = 3;
    private const int FontSize = 18;
    private const int Spacing = 10;

    private static readonly Vector2 ButtonSize = new(190f, 60f);

    private readonly GridContainer _grid = new() { Columns = ColumnCount };

    public void Initialize(Theme theme, StyleBox panelStyle)
    {
        Theme = theme;
        Visible = false;
        AddThemeStyleboxOverride("panel", panelStyle);
        _grid.AddThemeConstantOverride("h_separation", Spacing);
        _grid.AddThemeConstantOverride("v_separation", Spacing);
        AddChild(_grid);
        SetAnchorsPreset(LayoutPreset.Center);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.Both;
    }

    public void Add(string title, Action choose)
    {
        var button = new Button { Text = title, CustomMinimumSize = ButtonSize, FocusMode = FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", FontSize);
        button.Pressed += () =>
        {
            Visible = false;
            choose();
        };
        _grid.AddChild(button);
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (!Visible || inputEvent is not InputEventMouseButton { Pressed: true } press)
        {
            return;
        }

        if (GetGlobalRect().HasPoint(press.Position))
        {
            return;
        }

        Visible = false;
        GetViewport().SetInputAsHandled();
    }
}
