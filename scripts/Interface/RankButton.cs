using ArpgBase.Interface.Theming;
using Godot;

namespace ArpgBase.Interface;

public readonly record struct RankButtonState(
    int Rank,
    int MaximumRank,
    bool IsUnlocked,
    string Badge,
    string IconPath,
    Color AccentColor,
    int BonusRank = 0);

public partial class RankButton : Button
{
    private const int LabelFontSize = 12;

    private static readonly Color LockedColor = InterfacePalette.Groove;
    private static readonly Color LockedTint = new(0.3f, 0.3f, 0.34f);
    private static readonly Color BackgroundColor = InterfacePalette.Night;
    private static readonly Color BadgeColor = new(1f, 0.85f, 0.4f);
    private static readonly Color BonusRankColor = new(0.5f, 0.95f, 0.55f);

    private int _cornerRadius;
    private float _contentMargin;
    private Label _rankLabel = null!;
    private Label _badgeLabel = null!;
    private RankButtonState? _shownState;

    public void Initialize(float size, bool isRound, float? contentMargin = null)
    {
        _cornerRadius = isRound ? (int)(size / 2f) : 8;
        _contentMargin = contentMargin ?? (isRound ? 12f : 4f);
        CustomMinimumSize = Vector2.One * size;
        Size = CustomMinimumSize;
        FocusMode = FocusModeEnum.None;
        ExpandIcon = true;
        IconAlignment = HorizontalAlignment.Center;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        _rankLabel = AddLabel(HorizontalAlignment.Right, VerticalAlignment.Bottom, Colors.White);
        _badgeLabel = AddLabel(HorizontalAlignment.Left, VerticalAlignment.Top, BadgeColor);
    }

    public void Refresh(RankButtonState state)
    {
        if (state == _shownState)
        {
            return;
        }

        _shownState = state;
        var borderColor = state.Rank > 0
            ? state.AccentColor
            : state.IsUnlocked ? state.AccentColor.Darkened(0.5f) : LockedColor;
        Icon = GD.Load<Texture2D>(state.IconPath);
        _rankLabel.Text = state.BonusRank > 0
            ? $"{state.Rank}+{state.BonusRank}"
            : $"{state.Rank}/{state.MaximumRank}";
        _rankLabel.AddThemeColorOverride("font_color", state.BonusRank > 0 ? BonusRankColor : Colors.White);
        _badgeLabel.Text = state.Badge;
        ApplyIconColor(state.IsUnlocked ? Colors.White : LockedTint);
        foreach (var styleName in new[] { "normal", "hover", "pressed" })
        {
            AddThemeStyleboxOverride(styleName, CreateStyle(borderColor, state.Rank >= state.MaximumRank ? 4 : 2));
        }
    }

    private Label AddLabel(HorizontalAlignment horizontal, VerticalAlignment vertical, Color color)
    {
        var label = new Label
        {
            HorizontalAlignment = horizontal,
            VerticalAlignment = vertical,
            MouseFilter = MouseFilterEnum.Ignore
        };
        label.AddThemeFontSizeOverride("font_size", LabelFontSize);
        label.AddThemeConstantOverride("outline_size", 6);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        AddChild(label);
        label.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, margin: 1);
        return label;
    }

    private StyleBoxFlat CreateStyle(Color borderColor, int borderWidth)
    {
        var style = new StyleBoxFlat { BgColor = BackgroundColor, BorderColor = borderColor };
        style.SetBorderWidthAll(borderWidth);
        style.SetCornerRadiusAll(_cornerRadius);
        style.SetContentMarginAll(_contentMargin);
        return style;
    }

    private void ApplyIconColor(Color color)
    {
        AddThemeColorOverride("icon_normal_color", color);
        AddThemeColorOverride("icon_hover_color", color.Lightened(0.15f));
        AddThemeColorOverride("icon_pressed_color", color);
        AddThemeColorOverride("icon_hover_pressed_color", color);
    }
}
