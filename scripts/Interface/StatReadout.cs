using Godot;

namespace ArpgBase.Interface;

public partial class StatReadout : VBoxContainer
{
    private const float FlashSeconds = 0.25f;

    private static readonly Color RaisedColor = new(0.45f, 0.95f, 0.5f);
    private static readonly Color LoweredColor = new(1f, 0.45f, 0.4f);

    private readonly List<StatLine> _lines = [];

    private int _fontSize;
    private HorizontalAlignment _alignment;

    public static StatReadout ReplacePlaceholder(Label placeholder)
    {
        var readout = new StatReadout
        {
            _fontSize = placeholder.GetThemeFontSize("font_size"),
            _alignment = placeholder.HorizontalAlignment,
            MouseFilter = MouseFilterEnum.Ignore,
            OffsetLeft = placeholder.OffsetLeft,
            OffsetTop = placeholder.OffsetTop,
            OffsetRight = placeholder.OffsetRight,
            OffsetBottom = placeholder.OffsetBottom
        };
        readout.AddThemeConstantOverride("separation", 0);
        placeholder.AddSibling(readout);
        placeholder.QueueFree();
        return readout;
    }

    public void Display(IReadOnlyList<StatReading> readings)
    {
        for (var readingIndex = 0; readingIndex < readings.Count; readingIndex++)
        {
            var line = readingIndex < _lines.Count ? _lines[readingIndex] : AddLine();
            line.Display(readings[readingIndex]);
        }
    }

    public void ForgetShownValues()
    {
        foreach (var line in _lines)
        {
            line.Forget();
        }
    }

    private StatLine AddLine()
    {
        var label = new Label { HorizontalAlignment = _alignment, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", _fontSize);
        AddChild(label);
        var line = new StatLine(label);
        _lines.Add(line);
        return line;
    }

    private sealed class StatLine(Label label)
    {
        private StatReading? _shownReading;
        private Tween? _flashTween;

        public void Display(StatReading reading)
        {
            label.Text = $"{reading.Name}  {reading.ValueText}";
            var previousReading = _shownReading;
            _shownReading = reading;
            if (previousReading is null || previousReading.ValueText == reading.ValueText)
            {
                return;
            }

            Flash(reading.Value > previousReading.Value ? RaisedColor : LoweredColor);
        }

        public void Forget()
        {
            _shownReading = null;
            _flashTween?.Kill();
            label.Modulate = Colors.White;
        }

        private void Flash(Color color)
        {
            _flashTween?.Kill();
            label.Modulate = color;
            _flashTween = label.CreateTween();
            _flashTween.TweenProperty(label, "modulate", Colors.White, FlashSeconds)
                .SetEase(Tween.EaseType.In)
                .SetTrans(Tween.TransitionType.Sine);
        }
    }
}
