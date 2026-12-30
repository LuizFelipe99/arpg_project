using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class ActiveEffectIcon : Control
{
    private const float IconSize = 34f;
    private const float BorderWidth = 2f;
    private const float IconInset = 4f;
    private const float BadgeSize = 9f;
    private const float TimeHeight = 14f;
    private const int TimeFontSize = 12;

    private static readonly Color BackgroundColor = InterfacePalette.Night with { A = 0.9f };
    private static readonly Color OutlineColor = InterfacePalette.Night;

    private readonly Label _timeLabel = new();
    private Texture2D? _icon;
    private Color _effectColor;
    private bool _isBoon;

    public EffectPotionDefinition Effect { get; private set; } = null!;

    public void Initialize(EffectPotionDefinition effect)
    {
        Effect = effect;
        _effectColor = Color.FromHtml(effect.ColorHex);
        _isBoon = effect.Bonus >= 0f;
        _icon = effect.IconPath.Length > 0 ? GD.Load<Texture2D>(effect.IconPath) : null;
        CustomMinimumSize = new Vector2(IconSize, IconSize + TimeHeight);
        MouseFilter = MouseFilterEnum.Stop;
        _timeLabel.Position = new Vector2(0f, IconSize);
        _timeLabel.Size = new Vector2(IconSize, TimeHeight);
        _timeLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _timeLabel.MouseFilter = MouseFilterEnum.Ignore;
        _timeLabel.AddThemeFontSizeOverride("font_size", TimeFontSize);
        _timeLabel.AddThemeColorOverride("font_outline_color", Colors.Black);
        _timeLabel.AddThemeConstantOverride("outline_size", 4);
        AddChild(_timeLabel);
    }

    public void ShowRemainingTime(string remainingTime)
    {
        _timeLabel.Text = remainingTime;
    }

    public override void _Draw()
    {
        var frame = new Rect2(Vector2.Zero, Vector2.One * IconSize);
        DrawRect(frame, OutlineColor);
        DrawRect(frame.Grow(-BorderWidth), _effectColor);
        DrawRect(frame.Grow(-BorderWidth * 2f), BackgroundColor);
        if (_icon is not null)
        {
            DrawTextureRect(_icon, frame.Grow(-IconInset), false);
        }

        DrawBadge();
    }

    private void DrawBadge()
    {
        var corner = new Vector2(IconSize - BadgeSize - 1f, 1f);
        Vector2[] arrow = _isBoon
            ? [corner + new Vector2(BadgeSize / 2f, 0f), corner + new Vector2(BadgeSize, BadgeSize), corner + new Vector2(0f, BadgeSize)]
            : [corner, corner + new Vector2(BadgeSize, 0f), corner + new Vector2(BadgeSize / 2f, BadgeSize)];
        DrawColoredPolygon(arrow, _effectColor);
        DrawPolyline([.. arrow, arrow[0]], OutlineColor, 1.5f);
    }
}
