using ArpgBase.Interface.Theming;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Interface;

public partial class MinionCounter : PanelContainer
{
    private const float IconSize = 24f;
    private const int FontSize = 14;
    private const int IconGap = 3;
    private const int BorderWidth = 2;
    private const int CornerRadius = 4;
    private const int TextMargin = 6;

    private static readonly Color CountColor = new("f4ece0");
    private static readonly Color BackgroundColor = InterfacePalette.Night with { A = 0.88f };
    private static readonly Color BorderColor = InterfacePalette.Steel;
    private static readonly Color RestingTint = new(1f, 1f, 1f, 0.6f);

    private readonly Label _countLabel = new();

    public MinionDefinition Definition { get; private set; } = null!;

    public void Initialize(MinionDefinition definition)
    {
        Definition = definition;
        MouseFilter = MouseFilterEnum.Stop;
        AddThemeStyleboxOverride("panel", CreateBox());
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", IconGap);
        AddChild(row);
        row.AddChild(new TextureRect
        {
            Texture = GD.Load<Texture2D>(definition.IconPath),
            CustomMinimumSize = Vector2.One * IconSize,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = MouseFilterEnum.Ignore
        });
        _countLabel.MouseFilter = MouseFilterEnum.Ignore;
        _countLabel.VerticalAlignment = VerticalAlignment.Center;
        _countLabel.AddThemeFontSizeOverride("font_size", FontSize);
        _countLabel.AddThemeColorOverride("font_color", CountColor);
        _countLabel.AddThemeColorOverride("font_outline_color", Colors.Black);
        _countLabel.AddThemeConstantOverride("outline_size", 4);
        row.AddChild(_countLabel);
    }

    private static StyleBoxFlat CreateBox()
    {
        var box = new StyleBoxFlat { BgColor = BackgroundColor, BorderColor = BorderColor };
        box.SetBorderWidthAll(BorderWidth);
        box.SetCornerRadiusAll(CornerRadius);
        box.SetContentMarginAll(BorderWidth);
        box.ContentMarginRight = TextMargin;
        return box;
    }

    public void ShowCount(int standingCount, int limit)
    {
        _countLabel.Text = $"{standingCount}/{limit}";
        Modulate = standingCount > 0 ? Colors.White : RestingTint;
    }
}
