using ArpgBase.Interface.Theming;
using Godot;

namespace ArpgBase.Interface;

public readonly record struct GaugeReading(string Name, float Current, float Maximum, Color Color);

public partial class ResourceBar : Control
{
    private const float BarHeight = 18f;
    private const int FontSize = 12;

    private readonly CryptStyleBox _frame = CryptStyles.CreateBarFrame();
    private readonly GlossStyleBox _fill = CryptStyles.CreateBarFill(Colors.White);
    private readonly Label _label = new();
    private Func<GaugeReading?>? _readGauge;

    public void Initialize(Func<GaugeReading?> readGauge, float width)
    {
        _readGauge = readGauge;
        CustomMinimumSize = new Vector2(width, BarHeight);
        Size = CustomMinimumSize;
        MouseFilter = MouseFilterEnum.Ignore;
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        _label.VerticalAlignment = VerticalAlignment.Center;
        _label.MouseFilter = MouseFilterEnum.Ignore;
        _label.AddThemeFontSizeOverride("font_size", FontSize);
        _label.AddThemeColorOverride("font_outline_color", Colors.Black);
        _label.AddThemeConstantOverride("outline_size", 4);
        _label.Size = Size;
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

        var area = new Rect2(Vector2.Zero, Size);
        var interior = CryptStyles.FindBarInterior(area);
        var fillWidth = interior.Size.X * Mathf.Clamp(gauge.Current / gauge.Maximum, 0f, 1f);
        _fill.Color = gauge.Color;
        DrawStyleBox(_frame, area);
        DrawStyleBox(_fill, interior with { Size = new Vector2(fillWidth, interior.Size.Y) });
    }
}
