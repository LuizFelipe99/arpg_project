using Godot;

namespace ArpgBase.Interface.Workbench;

public partial class CraftActionBar : PanelContainer
{
    private const float BarHeight = 76f;
    private static string WorkingText => Localize("Trabalhando...");
    private static readonly Vector2 ButtonSize = new(176f, 36f);

    private readonly Label _messageLabel = WorkbenchStyle.CreateWrappedLabel(13, WorkbenchStyle.TextColor);
    private readonly Label _costLabel = WorkbenchStyle.CreateLabel(12, WorkbenchStyle.GoldColor);
    private readonly Button _actionButton = new() { FocusMode = FocusModeEnum.None, CustomMinimumSize = ButtonSize };

    public void Initialize(Action act)
    {
        CustomMinimumSize = new Vector2(0f, BarHeight);
        AddThemeStyleboxOverride("panel", WorkbenchStyle.CreateCardStyle(8));
        _messageLabel.VerticalAlignment = VerticalAlignment.Center;
        _messageLabel.MaxLinesVisible = 3;
        _costLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _actionButton.AddThemeFontSizeOverride("font_size", 16);
        _actionButton.Pressed += act;
        var actionColumn = WorkbenchStyle.Arrange<VBoxContainer>(2, _costLabel, _actionButton);
        actionColumn.Alignment = BoxContainer.AlignmentMode.Center;
        AddChild(WorkbenchStyle.Arrange<HBoxContainer>(14, _messageLabel, actionColumn));
    }

    public void DisplayMessage(CraftMessage message)
    {
        _messageLabel.Text = message.Text;
        _messageLabel.AddThemeColorOverride("font_color", message.Color);
    }

    public void DisplayAction(string text, bool isEnabled, bool isWorking)
    {
        _actionButton.Text = isWorking ? WorkingText : text;
        _actionButton.Disabled = !isEnabled || isWorking;
    }

    public void DisplayCost(long? goldCost, long availableGold)
    {
        _costLabel.Visible = goldCost is not null;
        if (goldCost is not { } cost)
        {
            return;
        }

        _costLabel.Text = cost == 0L ? Localize("Não gasta ouro") : Localize($"Custa {cost:N0} de ouro");
        _costLabel.AddThemeColorOverride("font_color", cost <= availableGold ? WorkbenchStyle.GoldColor : WorkbenchStyle.LossColor);
    }
}
