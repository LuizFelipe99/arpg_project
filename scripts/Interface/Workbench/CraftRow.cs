using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface.Workbench;

public partial class CraftRow : Button
{
    private const float RowHeight = 42f;
    private const float HorizontalMargin = 10f;
    private const float BarHeight = 3f;
    private const float IconSize = 26f;

    private static readonly Color BarTrackColor = new(1f, 1f, 1f, 0.08f);

    private readonly TextureRect _icon = WorkbenchStyle.CreateIcon(IconSize);
    private readonly Label _textLabel = WorkbenchStyle.CreateTrimmedLabel(13, WorkbenchStyle.TextColor);
    private readonly Label _captionLabel = WorkbenchStyle.CreateTrimmedLabel(11, WorkbenchStyle.MutedColor);
    private readonly Label _tagLabel = WorkbenchStyle.CreateLabel(12, WorkbenchStyle.MutedColor);
    private CraftRowContent? _content;

    public event Action<StatType>? Chosen;

    public void Initialize()
    {
        CustomMinimumSize = new Vector2(0f, RowHeight);
        FocusMode = FocusModeEnum.None;
        WorkbenchStyle.ApplyButtonStyle(this, false);
        Pressed += Choose;
        var texts = WorkbenchStyle.ArrangeTexts(-3, _textLabel, _captionLabel);
        var layout = WorkbenchStyle.Arrange<HBoxContainer>(8, _icon, texts, _tagLabel);
        WorkbenchStyle.FillButton(this, layout, HorizontalMargin);
        layout.OffsetBottom = -BarHeight;
    }

    public void Display(CraftRowContent content)
    {
        if (content == _content)
        {
            return;
        }

        if (content.IsChosen != (_content?.IsChosen ?? false))
        {
            WorkbenchStyle.ApplyButtonStyle(this, content.IsChosen);
        }

        _content = content;
        Disabled = content.ChoosableStat is null;
        _icon.Visible = content.IconPath is not null;
        _icon.Texture = content.IconPath is { } iconPath ? GD.Load<Texture2D>(iconPath) : null;
        DisplayText(_textLabel, content.Text, content.TextColor);
        DisplayText(_captionLabel, content.Caption, WorkbenchStyle.MutedColor);
        DisplayText(_tagLabel, content.Tag, content.TagColor);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_content?.Quality is not { } quality)
        {
            return;
        }

        var track = new Rect2(HorizontalMargin, Size.Y - BarHeight - 3f, Size.X - HorizontalMargin * 2f, BarHeight);
        DrawRect(track, BarTrackColor);
        DrawRect(track with { Size = new Vector2(track.Size.X * quality, BarHeight) }, StatLineDescriber.SelectQualityColor(quality));
    }

    private static void DisplayText(Label label, string text, Color color)
    {
        label.Text = text;
        label.Visible = text.Length > 0;
        label.AddThemeColorOverride("font_color", color);
    }

    private void Choose()
    {
        if (_content?.ChoosableStat is not { } stat)
        {
            return;
        }

        Chosen?.Invoke(stat);
    }
}
