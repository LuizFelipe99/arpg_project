using ArpgBase.Interface.Theming;
using Godot;

namespace ArpgBase.Interface;

public readonly record struct GaugeReading(string Name, float Current, float Maximum, Color Color);

public partial class ResourceBar : Control
{
    private const float BarHeight = 16f;
    private const float BorderWidth = 2f;
    private const int FontSize = 12;

    private static readonly Color Background = InterfacePalette.Night with { A = 0.85f };
    private static readonly Color Border = InterfacePalette.Night;

    private readonly Label _label = new();
    private Func<GaugeReading?>? _readGauge;

    public void Initialize(Func<GaugeReading?> readGauge, float width)
    {
        _readGauge = readGauge;
        CustomMinimumSize = new Vector2(width, BarHeight);
        Size = CustomMinimumSize;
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
        var reading = _readGauge?.Invoke();
        Visible = reading is not null;
        if (reading is not { } gauge)
        {
            return;
        }

        _label.Text = $"{gauge.Name} {Mathf.FloorToInt(gauge.Current)} / {gauge.Maximum:0}";
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_readGauge?.Invoke() is not { } gauge)
        {
            return;
        }

        DrawRect(new Rect2(Vector2.Zero, Size), Border);
        var inner = new Rect2(Vector2.One * BorderWidth, Size - Vector2.One * BorderWidth * 2f);
        DrawRect(inner, Background);
        DrawRect(new Rect2(inner.Position, new Vector2(inner.Size.X * gauge.Current / gauge.Maximum, inner.Size.Y)), gauge.Color);
    }
}
