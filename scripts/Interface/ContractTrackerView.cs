using ArpgBase.Contracts;
using ArpgBase.Interface.Theming;
using Godot;

namespace ArpgBase.Interface;

public partial class ContractTrackerView : VBoxContainer
{
    private const int TitleFontSize = 12;
    private const int LineFontSize = 12;

    private static readonly Color TitleColor = InterfacePalette.Portal;
    private static readonly Color PendingColor = InterfacePalette.Frost;
    private static readonly Color DoneColor = new(0.55f, 0.85f, 0.5f);

    private readonly Label _titleLabel = CreateLabel(TitleFontSize);
    private readonly List<Label> _lineLabels = [];
    private ContractTracker _tracker = null!;
    private bool _isDetailed;

    public void Initialize(ContractTracker tracker)
    {
        _tracker = tracker;
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 1);
        _titleLabel.Modulate = TitleColor;
        AddChild(_titleLabel);
        tracker.Changed += new FrameRefresh(this, Refresh).Request;
        Refresh();
    }

    public void ShowDetails(bool isDetailed)
    {
        _isDetailed = isDetailed;
        Refresh();
    }

    private void Refresh()
    {
        var contracts = _tracker.Contracts;
        var completedCount = contracts.Count(_tracker.Progress.IsComplete);
        _titleLabel.Text = Localize($"Contratos da semana  {completedCount}/{contracts.Count}");
        while (_lineLabels.Count < contracts.Count)
        {
            var lineLabel = CreateLabel(LineFontSize);
            _lineLabels.Add(lineLabel);
            AddChild(lineLabel);
        }

        for (var lineIndex = 0; lineIndex < _lineLabels.Count; lineIndex++)
        {
            _lineLabels[lineIndex].Visible = _isDetailed && lineIndex < contracts.Count;
            if (lineIndex < contracts.Count)
            {
                DisplayContract(_lineLabels[lineIndex], contracts[lineIndex]);
            }
        }
    }

    private void DisplayContract(Label lineLabel, WeeklyContract contract)
    {
        var progress = _tracker.Progress;
        var isComplete = progress.IsComplete(contract);
        lineLabel.Modulate = isComplete ? DoneColor : PendingColor;
        lineLabel.Text = isComplete
            ? $"✓ {contract.Description}"
            : $"{contract.Description}  {progress.GetProgress(contract)}/{contract.RequiredProgress}";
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
}
