using ArpgBase.Core;
using Godot;

namespace ArpgBase.Interface;

public partial class FrameRateCounter : Label
{
    private const double RefreshIntervalSeconds = 0.25d;
    private const double SmoothThreshold = 55d;
    private const double PlayableThreshold = 30d;
    private static readonly Color SmoothColor = new(0.55f, 0.95f, 0.55f);
    private static readonly Color PlayableColor = new(1f, 0.85f, 0.4f);
    private static readonly Color SlowColor = new(1f, 0.45f, 0.4f);

    private double _secondsUntilRefresh;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        HorizontalAlignment = HorizontalAlignment.Right;
        AddThemeFontSizeOverride("font_size", 14);
        AddThemeColorOverride("font_outline_color", Colors.Black);
        AddThemeConstantOverride("outline_size", 5);
        Visible = GameSettings.ShowsFrameRate;
    }

    public override void _Process(double delta)
    {
        Visible = GameSettings.ShowsFrameRate;
        _secondsUntilRefresh -= delta;
        if (!Visible || _secondsUntilRefresh > 0d)
        {
            return;
        }

        _secondsUntilRefresh = RefreshIntervalSeconds;
        var framesPerSecond = Engine.GetFramesPerSecond();
        var frameMilliseconds = framesPerSecond > 0d ? 1000d / framesPerSecond : 0d;
        Text = Localize($"{framesPerSecond:0} FPS  •  {frameMilliseconds:0.0} ms");
        Modulate = ChooseColor(framesPerSecond);
    }

    private static Color ChooseColor(double framesPerSecond)
    {
        if (framesPerSecond >= SmoothThreshold)
        {
            return SmoothColor;
        }

        return framesPerSecond >= PlayableThreshold ? PlayableColor : SlowColor;
    }
}
