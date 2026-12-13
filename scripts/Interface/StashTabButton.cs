using Godot;

namespace ArpgBase.Interface;

public partial class StashTabButton : Button
{
    private static readonly Vector2 MinimumSize = new(72f, 28f);

    public event Action<int>? Selected;
    public event Action<int>? EditRequested;
    public event Action<StashDragPayload, int>? PayloadDropped;

    public int TabIndex { get; private set; }

    public void Initialize(int tabIndex)
    {
        TabIndex = tabIndex;
        FocusMode = FocusModeEnum.None;
        CustomMinimumSize = MinimumSize;
        ClipText = true;
        AddThemeFontSizeOverride("font_size", 13);
        GuiInput += HandleGuiInput;
    }

    public void Display(string title, Color color, bool isSelected, bool isMarked)
    {
        Text = isMarked ? $"{title} •" : title;
        AddThemeColorOverride("font_color", isSelected ? Colors.White : color.Lightened(0.25f));
        AddThemeColorOverride("font_hover_color", Colors.White);
        foreach (var styleName in new[] { "normal", "hover", "pressed" })
        {
            AddThemeStyleboxOverride(styleName, CreateStyle(color, isSelected, styleName == "hover"));
        }
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data)
    {
        return TabIndex >= 0 && StashDragPayload.Read(data) is not null;
    }

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        if (StashDragPayload.Read(data) is not { } payload)
        {
            return;
        }

        PayloadDropped?.Invoke(payload, TabIndex);
    }

    private static StyleBoxFlat CreateStyle(Color color, bool isSelected, bool isHovered)
    {
        var background = isSelected ? color.Darkened(0.35f) : color.Darkened(isHovered ? 0.6f : 0.72f);
        var style = new StyleBoxFlat
        {
            BgColor = background,
            BorderColor = isSelected ? color.Lightened(0.2f) : color.Darkened(0.3f),
            ContentMarginLeft = 8f,
            ContentMarginRight = 8f
        };
        style.SetBorderWidthAll(isSelected ? 2 : 1);
        style.SetCornerRadiusAll(3);
        return style;
    }

    private void HandleGuiInput(InputEvent inputEvent)
    {
        if (inputEvent is not InputEventMouseButton { Pressed: true } mouseButton)
        {
            return;
        }

        switch (mouseButton.ButtonIndex)
        {
            case MouseButton.Left:
                Selected?.Invoke(TabIndex);
                return;
            case MouseButton.Right when TabIndex >= 0:
                Selected?.Invoke(TabIndex);
                EditRequested?.Invoke(TabIndex);
                return;
        }
    }
}
