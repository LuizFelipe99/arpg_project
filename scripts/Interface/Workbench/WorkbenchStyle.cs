using ArpgBase.Interface.Theming;
using Godot;

namespace ArpgBase.Interface.Workbench;

public static class WorkbenchStyle
{
    public static readonly Color TextColor = InterfacePalette.Frost;
    public static readonly Color MutedColor = InterfacePalette.Muted;
    public static readonly Color GoldColor = new(0.94f, 0.78f, 0.42f);
    public static readonly Color ChangeColor = new(1f, 0.7f, 0.36f);
    public static readonly Color GainColor = new(0.5f, 0.88f, 0.54f);
    public static readonly Color LossColor = new(1f, 0.48f, 0.42f);
    public static readonly Color AnchorColor = new(0.5f, 0.66f, 0.88f);

    private const int ScrollGap = 6;

    private static readonly Color CardColor = InterfacePalette.Raised with { A = 0.92f };
    private static readonly Color CardBorderColor = InterfacePalette.Groove;
    private static readonly Color HoverColor = InterfacePalette.Raised with { A = 0.96f };
    private static readonly Color HoverBorderColor = InterfacePalette.Steel;
    private static readonly Color ChosenColor = InterfacePalette.Chosen with { A = 0.98f };

    public static Label CreateLabel(int fontSize, Color color, string text = "")
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    public static Label CreateTrimmedLabel(int fontSize, Color color)
    {
        var label = CreateLabel(fontSize, color);
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        return label;
    }

    public static Label CreateWrappedLabel(int fontSize, Color color, string text = "")
    {
        var label = CreateLabel(fontSize, color, text);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return label;
    }

    public static Label CreateTitle(string text) => CreateLabel(14, InterfacePalette.Portal, text);

    public static TextureRect CreateIcon(float size)
    {
        return new TextureRect
        {
            CustomMinimumSize = new Vector2(size, size),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
    }

    public static StyleBoxFlat CreateCardStyle(int margin = 10) => CreateStyle(CardColor, CardBorderColor, margin);

    public static void ApplyButtonStyle(Button button, bool isChosen)
    {
        var restingStyle = isChosen ? CreateStyle(ChosenColor, InterfacePalette.Portal, 0) : CreateCardStyle(0);
        var hoverStyle = isChosen ? restingStyle : CreateStyle(HoverColor, HoverBorderColor, 0);
        button.AddThemeStyleboxOverride("normal", restingStyle);
        button.AddThemeStyleboxOverride("disabled", restingStyle);
        button.AddThemeStyleboxOverride("hover", hoverStyle);
        button.AddThemeStyleboxOverride("pressed", hoverStyle);
    }

    public static PanelContainer CreateCard(Control content, int margin = 10)
    {
        var card = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        card.AddThemeStyleboxOverride("panel", CreateCardStyle(margin));
        card.AddChild(content);
        return card;
    }

    public static TContainer Arrange<TContainer>(int separation, params Control[] controls)
        where TContainer : BoxContainer, new()
    {
        var container = new TContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        container.AddThemeConstantOverride("separation", separation);
        foreach (var control in controls)
        {
            container.AddChild(control);
        }

        return container;
    }

    public static VBoxContainer ArrangeTexts(int separation, params Control[] labels)
    {
        var texts = Arrange<VBoxContainer>(separation, labels);
        texts.Alignment = BoxContainer.AlignmentMode.Center;
        texts.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return texts;
    }

    public static ScrollContainer CreateScroll(Control content)
    {
        content.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var margin = new MarginContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        margin.AddThemeConstantOverride("margin_right", ScrollGap);
        margin.AddChild(content);
        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };
        scroll.AddChild(margin);
        return scroll;
    }

    public static void FillButton(Button button, Control content, float horizontalMargin)
    {
        button.AddChild(content);
        content.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        content.OffsetLeft = horizontalMargin;
        content.OffsetRight = -horizontalMargin;
    }

    private static StyleBoxFlat CreateStyle(Color background, Color border, int margin)
    {
        var style = new StyleBoxFlat { BgColor = background, BorderColor = border };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(6);
        style.CornerDetail = 1;
        style.SetContentMarginAll(margin);
        return style;
    }
}
