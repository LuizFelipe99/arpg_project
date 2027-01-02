using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class PlayerFrame : Control
{
    private const float BelowFrameGap = 6f;
    private const int PowerGaugeCount = 3;

    private static readonly Color NameColor = new("e0393e");
    private static readonly Color ValueColor = new("f4ece0");
    private static readonly Color LevelColor = new("ffe2b4");
    private static readonly Color ParagonColor = new("d6c2ff");

    private readonly PlayerFrameArt _art = new();
    private readonly FramedPortrait _portrait = new();
    private readonly VBoxContainer _belowFrame = new();
    private Player _player = null!;
    private PlayerFrameLayout _layout = null!;
    private Label _nameLabel = null!;
    private Label _healthLabel = null!;
    private Label _manaLabel = null!;
    private Label _levelLabel = null!;
    private Label _paragonLabel = null!;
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
        _portrait.Initialize(layout);
        AddChild(_portrait);
        AddChild(_art);
        CreateLabels();
        var barsArea = layout.ToScreen(layout.BarsLeft, 0, layout.BarWidth, 0);
        _belowFrame.Position = new Vector2(barsArea.Position.X, layout.Size.Y + BelowFrameGap);
        _belowFrame.MouseFilter = MouseFilterEnum.Ignore;
        _belowFrame.AddThemeConstantOverride("separation", (int)BelowFrameGap);
        AddChild(_belowFrame);
        AttachGauge(ReadResource, barsArea.Size.X);
        AttachGauge(ReadStyle, barsArea.Size.X);
        for (var gaugeIndex = 0; gaugeIndex < PowerGaugeCount; gaugeIndex++)
        {
            var powerIndex = gaugeIndex;
            AttachGauge(() => ReadPower(powerIndex), barsArea.Size.X);
        }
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

    private GaugeReading? ReadPower(int powerIndex)
    {
        return _player.Powers.Charged.ElementAtOrDefault(powerIndex) is { } power
            ? new GaugeReading(
                power.Definition.Name, power.Charge, power.MaximumCharge, new Color(power.Definition.ColorHex))
            : null;
    }

    public void ShowMinions(SkillTooltip tooltip)
    {
        var minionCounterBar = new MinionCounterBar { Position = _layout.MinionCounterPosition };
        minionCounterBar.Initialize(_player, tooltip);
        AddChild(minionCounterBar);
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
        _portrait.Display(character.Skin);
        ShowName(character);
        _healthLabel.Text = FrameLabel.DescribeResource(_player.Vitals.Health, stats.MaximumHealth);
        _manaLabel.Text = FrameLabel.DescribeResource(_player.Vitals.Mana, stats.MaximumMana);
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
        var label = FrameLabel.Create(area, fontSize, color);
        AddChild(label);
        return label;
    }
}
