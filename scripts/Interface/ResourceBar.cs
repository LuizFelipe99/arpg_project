using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class ResourceBar : Control
{
    private const float BarHeight = 16f;
    private const float BorderWidth = 2f;
    private const int FontSize = 12;

    private static readonly Color Background = new(0.08f, 0.06f, 0.06f, 0.85f);
    private static readonly Color Border = new(0.02f, 0.01f, 0.01f);

    private readonly Label _label = new();
    private PlayerVitals _vitals = null!;

    public void Initialize(PlayerVitals vitals, Vector2 position, float width)
    {
        _vitals = vitals;
        Position = position;
        Size = new Vector2(width, BarHeight);
        MouseFilter = MouseFilterEnum.Ignore;
        _label.Size = Size;
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        _label.VerticalAlignment = VerticalAlignment.Center;
        _label.MouseFilter = MouseFilterEnum.Ignore;
        _label.AddThemeFontSizeOverride("font_size", FontSize);
        _label.AddThemeColorOverride("font_outline_color", Colors.Black);
        _label.AddThemeConstantOverride("outline_size", 4);
        AddChild(_label);
    }

    public override void _Process(double delta)
    {
        var resource = _vitals?.Resource;
        Visible = resource is not null;
        if (resource is null)
        {
            return;
        }

        _label.Text = $"{resource.Definition.Name} {Mathf.FloorToInt(resource.Current)} / {resource.Definition.Maximum:0}";
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_vitals?.Resource is not { } resource)
        {
            return;
        }

        DrawRect(new Rect2(Vector2.Zero, Size), Border);
        var inner = new Rect2(Vector2.One * BorderWidth, Size - Vector2.One * BorderWidth * 2f);
        DrawRect(inner, Background);
        DrawRect(new Rect2(inner.Position, new Vector2(inner.Size.X * resource.Fraction, inner.Size.Y)), new Color(resource.Definition.ColorHex));
    }
}
