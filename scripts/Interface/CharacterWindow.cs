using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Interface;

public partial class CharacterWindow : PanelContainer
{
    private const float AttributeColumnWidth = 306f;
    private const float ButtonHeight = 32f;
    private const int PageSpacing = 18;
    private const int ScrollBarGap = 14;

    private static readonly Color ExperienceColor = new(1f, 1f, 1f, 0.6f);
    private static readonly Color SectionTitleColor = InterfacePalette.Portal;
    private static string[] PageTitles => [Localize("Personagem"), Localize("Paragon")];

    private readonly Label _titleLabel = new()
    {
        ThemeTypeVariation = "WindowTitle", HorizontalAlignment = HorizontalAlignment.Center
    };
    private readonly Label _experienceLabel = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly CharacterAttributeList _attributeList = new();
    private readonly CharacterStatSheet _statSheet = new();
    private readonly SkillTreeBoard _skillTreeBoard = new();
    private readonly Button _cosmeticButton = new() { ClipText = true };
    private readonly BuildBar _buildBar = new();
    private readonly PanelTabs _pageTabs = new();
    private readonly ParagonPage _paragonPage = new() { Visible = false, SizeFlagsVertical = SizeFlags.ExpandFill };

    private HBoxContainer _characterPage = null!;

    private Character _character = null!;

    public event Action? CharacterSwitchRequested;
    public event Action? CosmeticsRequested;
    public event Action<SkillDefinition>? AugmentsRequested;

    public void Initialize(Character character, GameCatalog catalog, SkillTooltip tooltip, Func<bool> isInTown)
    {
        _character = character;
        _buildBar.Initialize(character, isInTown);
        _attributeList.Initialize(character, catalog);
        _statSheet.Initialize(character);
        _skillTreeBoard.Initialize(character, catalog, tooltip);
        _skillTreeBoard.AugmentsRequested += skill => AugmentsRequested?.Invoke(skill);
        _paragonPage.Initialize(character, catalog.MapMechanics.Mechanics, tooltip);
        _pageTabs.Initialize(PageTitles, 0);
        _pageTabs.TabSelected += ShowPage;
        _characterPage = CreateBody();
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 8);
        content.AddChild(CreateHeader());
        content.AddChild(CreateNavigation());
        content.AddChild(_characterPage);
        content.AddChild(_paragonPage);
        AddChild(content);
        character.Changed += new FrameRefresh(this, RefreshWhenVisible).Request;
        VisibilityChanged += RefreshWhenVisible;
    }

    private void ShowPage(int pageIndex)
    {
        var showsParagon = pageIndex == 1;
        if (showsParagon)
        {
            _paragonPage.CustomMinimumSize = _characterPage.Size;
        }

        _characterPage.Visible = !showsParagon;
        _paragonPage.Visible = showsParagon;
        _pageTabs.Select(pageIndex);
        RefreshWhenVisible();
    }

    private HBoxContainer CreateHeader()
    {
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 12);
        _experienceLabel.HorizontalAlignment = HorizontalAlignment.Right;
        _experienceLabel.VerticalAlignment = VerticalAlignment.Center;
        _experienceLabel.Modulate = ExperienceColor;
        _experienceLabel.AddThemeFontSizeOverride("font_size", 13);
        var closeButton = CreateButton(string.Empty, () => Visible = false);
        closeButton.ThemeTypeVariation = "CloseButton";
        closeButton.CustomMinimumSize = new Vector2(34f, ButtonHeight);
        header.AddChild(_titleLabel);
        header.AddChild(_experienceLabel);
        header.AddChild(closeButton);
        return header;
    }

    private HBoxContainer CreateBody()
    {
        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", PageSpacing);
        var attributeColumn = new VBoxContainer { CustomMinimumSize = new Vector2(AttributeColumnWidth, 0f) };
        attributeColumn.AddThemeConstantOverride("separation", 10);
        attributeColumn.AddChild(CreateSectionTitle(Localize("Atributos")));
        attributeColumn.AddChild(_attributeList);
        attributeColumn.AddChild(CreateSectionTitle(Localize("Status")));
        var statScroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Reserve
        };
        var statMargin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        statMargin.AddThemeConstantOverride("margin_right", ScrollBarGap);
        statMargin.AddChild(_statSheet);
        statScroll.AddChild(statMargin);
        attributeColumn.AddChild(statScroll);
        body.AddChild(attributeColumn);
        body.AddChild(new VSeparator());
        var skillColumn = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        skillColumn.AddThemeConstantOverride("separation", 8);
        skillColumn.AddChild(_buildBar);
        skillColumn.AddChild(_skillTreeBoard);
        body.AddChild(skillColumn);
        return body;
    }

    private HBoxContainer CreateNavigation()
    {
        var navigation = new HBoxContainer();
        navigation.AddThemeConstantOverride("separation", 8);
        _pageTabs.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        navigation.AddChild(_pageTabs);
        _cosmeticButton.CustomMinimumSize = new Vector2(110f, ButtonHeight);
        _cosmeticButton.FocusMode = FocusModeEnum.None;
        _cosmeticButton.Pressed += () => CosmeticsRequested?.Invoke();
        navigation.AddChild(_cosmeticButton);
        navigation.AddChild(CreateButton(Localize("Trocar personagem"), () => CharacterSwitchRequested?.Invoke()));
        navigation.AddChild(CreateButton(Localize("Redistribuir atributos"), _character.ResetAttributes));
        navigation.AddChild(CreateButton(Localize("Redistribuir magias"), _character.Skills.Reset));
        return navigation;
    }

    private static Label CreateSectionTitle(string text)
    {
        var titleLabel = new Label
        {
            Text = text, Modulate = SectionTitleColor, ThemeTypeVariation = "SectionTitle"
        };
        titleLabel.AddThemeFontSizeOverride("font_size", 16);
        return titleLabel;
    }

    private static Button CreateButton(string text, Action pressed)
    {
        var button = new Button
        {
            Text = text,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(0f, ButtonHeight)
        };
        button.AddThemeFontSizeOverride("font_size", 13);
        button.Pressed += pressed;
        return button;
    }

    private void RefreshWhenVisible()
    {
        if (!Visible)
        {
            return;
        }

        _titleLabel.Text = Localize($"{_character.Name}  •  {_character.Class.Name}  •  Nível {_character.Level}")
            + DescribeParagonLevel();
        _experienceLabel.Text = DescribeExperience() + DescribeRiftRecord();
        _cosmeticButton.Text = Localize("Cosméticos");
        if (_paragonPage.Visible)
        {
            _paragonPage.Refresh();
            return;
        }

        _attributeList.Refresh();
        _statSheet.Refresh();
        _skillTreeBoard.Refresh();
        _buildBar.Refresh();
    }

    private string DescribeParagonLevel()
    {
        return _character.IsAtMaximumLevel ? Localize($"  •  Paragon {_character.Paragon.Level}") : string.Empty;
    }

    private string DescribeExperience()
    {
        if (!_character.IsAtMaximumLevel)
        {
            return Localize($"Experiência {_character.Experience:N0} / {_character.ExperienceToNextLevel:N0}");
        }

        var paragon = _character.Paragon;
        return paragon.IsAtMaximumLevel
            ? Localize("Paragon máximo")
            : Localize($"Experiência de Paragon {paragon.Experience:N0} / {paragon.ExperienceToNextLevel:N0}");
    }

    private string DescribeRiftRecord()
    {
        var highestRiftLevel = _character.World.HighestRiftLevel;
        return highestRiftLevel > 0 ? Localize($"  •  Maior Fenda: {highestRiftLevel}") : string.Empty;
    }
}
