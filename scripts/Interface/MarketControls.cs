using Godot;

namespace ArpgBase.Interface;

public static class MarketControls
{
    private const int FontSize = 13;

    public static Button CreateButton(string text, Action press, Vector2 minimumSize = default)
    {
        var button = new Button
        {
            Text = text,
            FocusMode = Control.FocusModeEnum.None,
            CustomMinimumSize = minimumSize
        };
        button.AddThemeFontSizeOverride("font_size", FontSize);
        button.Pressed += press;
        return button;
    }

    public static OptionButton CreateOption(IEnumerable<string> names, Action choose)
    {
        var option = new OptionButton
        {
            FocusMode = Control.FocusModeEnum.None,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            ClipText = true,
            FitToLongestItem = false
        };
        option.AddThemeFontSizeOverride("font_size", FontSize);
        foreach (var name in names)
        {
            option.AddItem(name);
        }

        option.ItemSelected += _ => choose();
        return option;
    }

    public static HBoxContainer CreateRow(params Control[] controls)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        foreach (var control in controls)
        {
            row.AddChild(control);
        }

        return row;
    }
}
