using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class PlayerFrame : Control
{
    private const float BelowFrameGap = 6f;

    private static readonly Color NameColor = new("e0393e");
    private static readonly Color ValueColor = new("f4ece0");
    private static readonly Color LevelColor = new("f2d48a");
    private static readonly Color ParagonColor = new("d6c2ff");

    private readonly PlayerFrameArt _art = new();
    private readonly CharacterPortrait _portrait = new();
    private readonly VBoxContainer _belowFrame = new();
    private Player _player = null!;
    private PlayerFrameLayout _layout = null!;
    private Label _nameLabel = null!;
    private Label _healthLabel = null!;
    private Label _manaLabel = null!;
    private Label _levelLabel = null!;
    private Label _paragonLabel = null!;
    private SkinDefinition? _shownSkin;
    private TitleDefinition? _shownTitle;

    public void Initialize(Player player, PlayerFrameLayout layout)
    {
        _player = player;
        _layout = layout;
        MouseFilter = MouseFilterEnum.Ignore;
        Position = new Vector2(layout.MarginLeft, layout.MarginTop);
        Size = layout.Size;
        _art.Initialize(layout);
        _art.Size = layout.Size;
        AddChild(_art);
        AddChild(_portrait);
        CreateLabels();
        var barsArea = layout.ToScreen(layout.BarsLeft, 0, layout.BarWidth, 0);
        _belowFrame.Position = new Vector2(barsArea.Position.X, layout.Size.Y + BelowFrameGap);
        _belowFrame.MouseFilter = MouseFilterEnum.Ignore;
        _belowFrame.AddThemeConstantOverride("separation", (int)BelowFrameGap);
        AddChild(_belowFrame);
        AttachGauge(ReadResource, barsArea.Size.X);
        AttachGauge(ReadStyle, barsArea.Size.X);
    }

    private void AttachGauge(Func<GaugeReading?> readGauge, float width)
    {
        var gaugeBar = new ResourceBar();
        gaugeBar.Initialize(readGauge, width);
        AttachBelow(gaugeBar);
    }

    private GaugeReading? ReadResource()
    {
        return _player.Vitals.Resource is { } resource
            ? new GaugeReading(
                resource.Definition.Name,
                resource.Current,
                resource.Definition.Maximum,
                new Color(resource.Definition.ColorHex))
            : null;
    }

    private GaugeReading? ReadStyle()
    {
        var style = _player.Style;
        return new GaugeReading(
            style.Definition.Name, style.Charge, style.Definition.MaximumCharge, new Color(style.Definition.ColorHex));
    }

    public void AttachBelow(Control control)
    {
        _belowFrame.AddChild(control);
    }

    public override void _Process(double delta)
    {
        if (_player is null)
        {
            return;
        }

        var character = _player.Character;
        var stats = character.Stats;
        ShowPortrait(character.Skin);
        ShowName(character);
        _healthLabel.Text = DescribeResource(_player.Vitals.Health, stats.MaximumHealth);
        _manaLabel.Text = DescribeResource(_player.Vitals.Mana, stats.MaximumMana);
        _levelLabel.Text = character.Level.ToString();
        var showsParagon = _layout.ShowsParagon && character.IsAtMaximumLevel;
        _paragonLabel.Visible = showsParagon;
        _paragonLabel.Text = character.Paragon.Level.ToString();
        _art.Display(
            _player.Vitals.Health / stats.MaximumHealth,
            _player.Vitals.Mana / stats.MaximumMana,
            character.ExperienceRatio,
            showsParagon);
    }

    private void ShowName(Character character)
    {
        var title = character.Titles.Worn;
        if (title == _shownTitle)
        {
            return;
        }

        _shownTitle = title;
        _nameLabel.Text = title.IsEmpty ? character.Class.Name : title.Name;
        _nameLabel.AddThemeColorOverride("font_color", title.IsEmpty ? NameColor : Color.FromHtml(title.Color));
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

    private void CreateLabels()
    {
        var layout = _layout;
        _nameLabel = CreateLabel(
            layout.ToScreen(layout.BarsLeft, 0, layout.BarWidth, layout.NameHeight - 1),
            layout.NameFontSize,
            NameColor);
        _nameLabel.HorizontalAlignment = HorizontalAlignment.Left;
        _healthLabel = CreateLabel(
            layout.ToScreen(layout.BarsLeft, layout.HealthTop, layout.BarWidth, layout.HealthHeight),
            layout.ValueFontSize,
            ValueColor);
        _manaLabel = CreateLabel(
            layout.ToScreen(layout.BarsLeft, layout.ManaTop, layout.BarWidth, layout.ManaHeight),
            layout.ValueFontSize,
            ValueColor);
        _levelLabel = CreateLabel(
            layout.ToScreen(
                layout.LevelBadgeLeft, layout.LevelBadgeTop, layout.LevelBadgeWidth, layout.LevelBadgeHeight - 3),
            layout.LevelFontSize,
            LevelColor);
        _paragonLabel = CreateLabel(
            layout.ToScreen(
                layout.ParagonBadgeLeft, layout.ParagonBadgeTop, layout.ParagonBadgeSize, layout.ParagonBadgeSize),
            layout.ParagonFontSize,
            ParagonColor);
    }

    private Label CreateLabel(Rect2 area, int fontSize, Color color)
    {
        var label = new Label
        {
            Position = area.Position,
            Size = area.Size,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 4);
        AddChild(label);
        return label;
    }

    private static string DescribeResource(float currentValue, float maximumValue)
    {
        return $"{Mathf.CeilToInt(currentValue)} / {Mathf.CeilToInt(maximumValue)}";
    }
}
