using Godot;

namespace ArpgBase.Interface;

public partial class TooltipCard : PanelContainer
{
    private const float TextWidth = 212f;

    private static readonly Color BackgroundColor = new(0.06f, 0.05f, 0.08f, 0.97f);
    private static readonly Color HeadingColor = new(0.72f, 0.53f, 0.29f);

    private readonly Label _headingLabel = new();
    private readonly RichTextLabel _descriptionLabel = new();

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkBegin;
        _headingLabel.Modulate = HeadingColor;
        _headingLabel.AddThemeFontSizeOverride("font_size", 12);
        _descriptionLabel.BbcodeEnabled = true;
        _descriptionLabel.FitContent = true;
        _descriptionLabel.ScrollActive = false;
        _descriptionLabel.MouseFilter = MouseFilterEnum.Ignore;
        _descriptionLabel.CustomMinimumSize = new Vector2(TextWidth, 0f);
        _descriptionLabel.AddThemeFontSizeOverride("normal_font_size", 13);

        var content = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        content.AddThemeConstantOverride("separation", 2);
        content.AddChild(_headingLabel);
        content.AddChild(_descriptionLabel);
        AddChild(content);
    }

    public void Display(string heading, string description, Color borderColor)
    {
        _headingLabel.Text = heading;
        _headingLabel.Visible = heading.Length > 0;
        _descriptionLabel.Text = description;

        var style = new StyleBoxFlat { BgColor = BackgroundColor, BorderColor = borderColor };
        style.SetBorderWidthAll(2);
        style.BorderWidthTop = 5;
        style.SetContentMarginAll(12f);
        AddThemeStyleboxOverride("panel", style);
    }
}
