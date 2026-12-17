using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class PlayerFrame : Control
{
    private const float ResourceBarGap = 6f;

    private static readonly Color NameColor = new("e0393e");
    private static readonly Color ValueColor = new("f4ece0");
    private static readonly Color LevelColor = new("f2d48a");
    private static readonly Color ParagonColor = new("d6c2ff");

    private readonly PlayerFrameArt _art = new();
    private readonly CharacterPortrait _portrait = new();
    private Player _player = null!;
    private PlayerFrameLayout _layout = null!;
    private Label _nameLabel = null!;
    private Label _healthLabel = null!;
    private Label _manaLabel = null!;
    private Label _levelLabel = null!;
    private Label _paragonLabel = null!;
    private SkinDefinition? _shownSkin;

    public Func<int> ParagonLevel { get; set; } = () => 0;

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
        var resourceBar = new ResourceBar();
        var barsArea = layout.ToScreen(layout.BarsLeft, 0, layout.BarWidth, 0);
        resourceBar.Initialize(player.Vitals, new Vector2(barsArea.Position.X, layout.Size.Y + ResourceBarGap), barsArea.Size.X);
        AddChild(resourceBar);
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
        _nameLabel.Text = character.Class.Name;
        _healthLabel.Text = DescribeResource(_player.Vitals.Health, stats.MaximumHealth);
        _manaLabel.Text = DescribeResource(_player.Vitals.Mana, stats.MaximumMana);
        _levelLabel.Text = character.Level.ToString();
        _paragonLabel.Visible = _layout.ShowsParagon;
        _paragonLabel.Text = ParagonLevel().ToString();
        _art.Display(
            _player.Vitals.Health / stats.MaximumHealth,
            _player.Vitals.Mana / stats.MaximumMana,
            character.Experience / character.ExperienceToNextLevel,
            _layout.ShowsParagon);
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
