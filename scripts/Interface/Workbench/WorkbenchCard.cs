using Godot;

namespace ArpgBase.Interface.Workbench;

public partial class WorkbenchCard : Button
{
    private const float HorizontalMargin = 10f;
    private const float UnavailableOpacity = 0.5f;

    private readonly List<TextureRect> _icons = [];
    private readonly Label _titleLabel = WorkbenchStyle.CreateTrimmedLabel(14, WorkbenchStyle.TextColor);
    private readonly Label _captionLabel = WorkbenchStyle.CreateTrimmedLabel(12, WorkbenchStyle.MutedColor);
    private readonly Label _amountLabel = WorkbenchStyle.CreateLabel(14, WorkbenchStyle.TextColor);
    private HBoxContainer _content = null!;
    private bool _isChosen;

    public void Initialize(float height, float iconSize, int iconCount = 1)
    {
        CustomMinimumSize = new Vector2(0f, height);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        FocusMode = FocusModeEnum.None;
        WorkbenchStyle.ApplyButtonStyle(this, false);
        var iconRow = WorkbenchStyle.Arrange<HBoxContainer>(2);
        for (var iconIndex = 0; iconIndex < iconCount; iconIndex++)
        {
            var icon = WorkbenchStyle.CreateIcon(iconSize);
            _icons.Add(icon);
            iconRow.AddChild(icon);
        }

        var texts = WorkbenchStyle.ArrangeTexts(-1, _titleLabel, _captionLabel);
        _content = WorkbenchStyle.Arrange<HBoxContainer>(10, iconRow, texts, _amountLabel);
        WorkbenchStyle.FillButton(this, _content, HorizontalMargin);
    }

    public void Display(string title, string caption, Color titleColor, string amount = "")
    {
        _titleLabel.Text = title;
        _titleLabel.AddThemeColorOverride("font_color", titleColor);
        _captionLabel.Text = caption;
        _amountLabel.Text = amount;
        _amountLabel.Visible = amount.Length > 0;
    }

    public void DisplayIcons(params Texture2D[] textures)
    {
        for (var iconIndex = 0; iconIndex < _icons.Count; iconIndex++)
        {
            _icons[iconIndex].Texture = textures.ElementAtOrDefault(iconIndex);
        }
    }

    public void DisplayState(bool isChosen, bool isAvailable)
    {
        _content.Modulate = isAvailable ? Colors.White : new Color(1f, 1f, 1f, UnavailableOpacity);
        if (isChosen == _isChosen)
        {
            return;
        }

        _isChosen = isChosen;
        WorkbenchStyle.ApplyButtonStyle(this, isChosen);
    }
}
