using ArpgBase.Interface.Theming;
using ArpgBase.Rifts;
using Godot;

namespace ArpgBase.Interface;

public partial class RiftTracker : VBoxContainer
{
    private static readonly Color OverTimeColor = new(1f, 0.45f, 0.4f);
    private static readonly Color StatusColor = InterfacePalette.Frost;
    private static readonly Color RulesColor = new(1f, 0.78f, 0.55f);
    private static readonly Color RemainingColor = new(0.85f, 0.8f, 1f);

    private readonly Label _titleLabel = CreateLabel(15);
    private readonly ProgressBar _progressBar = new()
    {
        CustomMinimumSize = new Vector2(222f, 10f),
        MaxValue = 1d,
        Step = 0.001d,
        ShowPercentage = false,
        MouseFilter = MouseFilterEnum.Ignore
    };
    private readonly Label _statusLabel = CreateLabel(13);
    private readonly Label _remainingLabel = CreateLabel(13);
    private readonly Label _rulesLabel = CreateLabel(12);

    private RiftRun? _run;

    public void Initialize(Color riftColor)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 3);
        _titleLabel.Modulate = riftColor;
        _rulesLabel.Modulate = RulesColor;
        _remainingLabel.Modulate = RemainingColor;
        _progressBar.AddThemeStyleboxOverride("background", CreateBox(InterfacePalette.Night with { A = 0.85f }));
        _progressBar.AddThemeStyleboxOverride("fill", CreateBox(riftColor.Darkened(0.15f)));
        AddChild(_titleLabel);
        AddChild(_progressBar);
        AddChild(_statusLabel);
        AddChild(_remainingLabel);
        AddChild(_rulesLabel);
        Visible = false;
    }

    public void Track(RiftRun? run)
    {
        _run = run;
        Visible = run is not null;
        if (run is null)
        {
            return;
        }

        _titleLabel.Text = Localize($"Fenda nível {run.Plan.Level}");
        _rulesLabel.Text = RiftTexts.DescribeModifiers(run.Plan.Modifiers);
        _rulesLabel.Visible = run.Plan.Modifiers.Count > 0;
    }

    public override void _Process(double delta)
    {
        if (_run is null)
        {
            return;
        }

        _progressBar.Value = _run.IsCompleted || _run.Phase == RiftPhase.GuardianAwake ? 1d : _run.Progress;
        _statusLabel.Text = RiftTexts.DescribeStatus(_run);
        _statusLabel.Modulate = _run.IsOverTime && !_run.WasCompletedInTime ? OverTimeColor : StatusColor;
        _remainingLabel.Text = RiftTexts.DescribeRemainingMonsters(_run);
        _remainingLabel.Visible = _remainingLabel.Text.Length > 0;
    }

    private static Label CreateLabel(int fontSize)
    {
        var label = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 5);
        return label;
    }

    private static StyleBoxFlat CreateBox(Color color)
    {
        return new StyleBoxFlat
        {
            BgColor = color,
            CornerRadiusTopLeft = 3,
            CornerRadiusTopRight = 3,
            CornerRadiusBottomLeft = 3,
            CornerRadiusBottomRight = 3
        };
    }
}
