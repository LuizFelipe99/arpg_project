using Godot;

namespace ArpgBase.Interface;

public partial class PanelHeader : HBoxContainer
{
    private static readonly Vector2 CloseButtonSize = new(34f, 30f);

    public void Initialize(string title, Action close)
    {
        var closeButton = new Button
        {
            ThemeTypeVariation = "CloseButton",
            TooltipText = Localize("Fechar"),
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = CloseButtonSize
        };
        closeButton.Pressed += close;
        AddChild(new Control { CustomMinimumSize = CloseButtonSize, MouseFilter = MouseFilterEnum.Ignore });
        AddChild(new Label
        {
            Text = title,
            ThemeTypeVariation = "WindowTitle",
            HorizontalAlignment = HorizontalAlignment.Center,
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        });
        AddChild(closeButton);
    }
}
