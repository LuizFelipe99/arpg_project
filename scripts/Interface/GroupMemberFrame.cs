using ArpgBase.Online;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class GroupMemberFrame : Control
{
    private const int StatusHeight = 8;

    private static readonly Color NameColor = new("9fd8ff");
    private static readonly Color ValueColor = new("f4ece0");
    private static readonly Color LevelColor = new("e4f1fa");
    private static readonly Color DistantColor = new("c3bdd0");
    private static readonly Color DownColor = new("ff8a80");
    private static readonly Color NearbyTint = Colors.White;
    private static readonly Color DistantTint = new(1f, 1f, 1f, 0.6f);

    private readonly PlayerFrameArt _art = new();
    private readonly CharacterPortrait _portrait = new();
    private PlayerFrameLayout _layout = null!;
    private Label _healthLabel = null!;
    private Label _levelLabel = null!;
    private Label _statusLabel = null!;
    private SkinDefinition? _shownSkin;

    public void Initialize(string memberName, PlayerFrameLayout layout)
    {
        _layout = layout;
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = layout.Size;
        _art.Initialize(layout);
        _art.Size = layout.Size;
        AddChild(_art);
        AddChild(_portrait);
        AddName(memberName);
        AddReadings();
    }

    public void Display(PlayerLook look, MemberVitals? vitals, bool isNearby)
    {
        ShowPortrait(look.Skin);
        _levelLabel.Text = look.Level.ToString();
        Modulate = isNearby ? NearbyTint : DistantTint;
        _healthLabel.Text = vitals is { } reading
            ? FrameLabel.DescribeResource(reading.Health, reading.MaximumHealth)
            : string.Empty;
        _art.Display(vitals?.HealthRatio ?? 0f, vitals?.ManaRatio ?? 0f, 0f, false);
        ShowStatus(vitals is { IsDown: true }, isNearby);
    }

    private void ShowStatus(bool isDown, bool isNearby)
    {
        _statusLabel.Visible = isDown || !isNearby;
        _statusLabel.Text = isDown ? Localize("Caído") : Localize("Em outro lugar");
        _statusLabel.AddThemeColorOverride("font_color", isDown ? DownColor : DistantColor);
    }

    private void ShowPortrait(SkinDefinition skin)
    {
        if (skin == _shownSkin)
        {
            return;
        }

        _shownSkin = skin;
        var inset = _layout.PortraitInset;
        var inner = _layout.PortraitSize - inset * 2;
        var area = _layout.ToScreen(inset, inset, inner, inner);
        _portrait.Display(skin, area.Size.X);
        _portrait.Position = area.Position;
        _portrait.Size = area.Size;
    }

    private void AddName(string memberName)
    {
        var nameLabel = AddLabel(
            _layout.ToScreen(_layout.BarsLeft, 0, _layout.BarWidth, _layout.NameHeight - 1),
            _layout.NameFontSize,
            NameColor);
        nameLabel.HorizontalAlignment = HorizontalAlignment.Left;
        nameLabel.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        nameLabel.Text = memberName;
    }

    private void AddReadings()
    {
        _healthLabel = AddLabel(
            _layout.ToScreen(_layout.BarsLeft, _layout.HealthTop, _layout.BarWidth, _layout.HealthHeight),
            _layout.ValueFontSize,
            ValueColor);
        _levelLabel = AddLabel(
            _layout.ToScreen(
                _layout.LevelBadgeLeft, _layout.LevelBadgeTop, _layout.LevelBadgeWidth, _layout.LevelBadgeHeight - 2),
            _layout.LevelFontSize,
            LevelColor);
        _statusLabel = AddLabel(
            _layout.ToScreen(_layout.BarsLeft, _layout.ExperienceTop + 1, _layout.BarWidth, StatusHeight),
            _layout.ValueFontSize,
            DistantColor);
        _statusLabel.HorizontalAlignment = HorizontalAlignment.Left;
    }

    private Label AddLabel(Rect2 area, int fontSize, Color color)
    {
        var label = FrameLabel.Create(area, fontSize, color);
        AddChild(label);
        return label;
    }
}
