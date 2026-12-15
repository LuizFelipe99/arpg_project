using ArpgBase.Core;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Interface;

public partial class CharacterWindow : PanelContainer
{
    private const float AttributeColumnWidth = 300f;
    private const float ButtonHeight = 32f;
    private const int PageSpacing = 18;

    private static readonly string[] TabTitles = ["Atributos  [C]", "Magias  [K]"];
    private static readonly Color ExperienceColor = new(1f, 1f, 1f, 0.6f);
    private static readonly Color SectionTitleColor = new(0.93f, 0.72f, 0.28f);

    private readonly Label _titleLabel = new() { ThemeTypeVariation = "WindowTitle" };
    private readonly Label _experienceLabel = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly PanelTabs _tabs = new();
    private readonly CharacterAttributeList _attributeList = new();
    private readonly CharacterStatSheet _statSheet = new();
    private readonly SkillTreeBoard _skillTreeBoard = new();
    private readonly Button _skinButton = new() { ClipText = true };
    private readonly BuildBar _buildBar = new();
    private readonly Dictionary<CharacterWindowTab, Control> _pages = [];
    private readonly Dictionary<CharacterWindowTab, Button> _resetButtons = [];

    private Character _character = null!;

    public event Action? CharacterSwitchRequested;
    public event Action<SkillDefinition>? AugmentsRequested;

    public CharacterWindowTab ActiveTab { get; private set; } = CharacterWindowTab.Attributes;

    public void Initialize(Character character, GameCatalog catalog, SkillTooltip tooltip, Func<bool> isInTown)
    {
        _character = character;
        _buildBar.Initialize(character, isInTown);
        _attributeList.Initialize(character, catalog);
        _statSheet.Initialize(character);
        _skillTreeBoard.Initialize(character, catalog, tooltip);
        _skillTreeBoard.AugmentsRequested += skill => AugmentsRequested?.Invoke(skill);
        _tabs.Initialize(TabTitles, 0);
        _tabs.TabSelected += tabIndex => ShowTab((CharacterWindowTab)tabIndex);
        _pages[CharacterWindowTab.Attributes] = CreateAttributesPage();
        _pages[CharacterWindowTab.Skills] = CreateSkillsPage();
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 10);
        content.AddChild(CreateHeader());
        content.AddChild(_tabs);
        foreach (var page in _pages.Values)
        {
            content.AddChild(page);
        }

        content.AddChild(CreateFooter());
        AddChild(content);
        ShowTab(ActiveTab);
        character.Changed += RefreshWhenVisible;
        VisibilityChanged += RefreshWhenVisible;
    }

    public void Toggle(CharacterWindowTab tab)
    {
        if (Visible && ActiveTab == tab)
        {
            Visible = false;
            return;
        }

        ShowTab(tab);
        Visible = true;
    }

    private void ShowTab(CharacterWindowTab tab)
    {
        ActiveTab = tab;
        _tabs.Select((int)tab);
        foreach (var (pageTab, page) in _pages)
        {
            page.Visible = pageTab == tab;
            _resetButtons[pageTab].Visible = pageTab == tab;
        }
    }

    private HBoxContainer CreateHeader()
    {
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 12);
        _experienceLabel.HorizontalAlignment = HorizontalAlignment.Right;
        _experienceLabel.VerticalAlignment = VerticalAlignment.Center;
        _experienceLabel.Modulate = ExperienceColor;
        _experienceLabel.AddThemeFontSizeOverride("font_size", 13);
        var closeButton = CreateButton("X", () => Visible = false);
        closeButton.CustomMinimumSize = new Vector2(34f, ButtonHeight);
        header.AddChild(_titleLabel);
        header.AddChild(_experienceLabel);
        header.AddChild(closeButton);
        return header;
    }

    private HBoxContainer CreateAttributesPage()
    {
        var page = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        page.AddThemeConstantOverride("separation", PageSpacing);
        var attributeColumn = new VBoxContainer { CustomMinimumSize = new Vector2(AttributeColumnWidth, 0f) };
        attributeColumn.AddThemeConstantOverride("separation", 10);
        attributeColumn.AddChild(CreateSectionTitle("Atributos"));
        attributeColumn.AddChild(_attributeList);
        var statColumn = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        statColumn.AddThemeConstantOverride("separation", 10);
        statColumn.AddChild(CreateSectionTitle("Status"));
        statColumn.AddChild(_statSheet);
        page.AddChild(attributeColumn);
        page.AddChild(new VSeparator());
        page.AddChild(statColumn);
        return page;
    }

    private VBoxContainer CreateSkillsPage()
    {
        var page = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        page.AddThemeConstantOverride("separation", 8);
        page.AddChild(_buildBar);
        page.AddChild(_skillTreeBoard);
        return page;
    }

    private HBoxContainer CreateFooter()
    {
        var footer = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        footer.AddThemeConstantOverride("separation", 10);
        _skinButton.CustomMinimumSize = new Vector2(190f, ButtonHeight);
        _skinButton.FocusMode = FocusModeEnum.None;
        _skinButton.Pressed += _character.WearNextSkin;
        _resetButtons[CharacterWindowTab.Attributes] = CreateButton("Redistribuir atributos", _character.ResetAttributes);
        _resetButtons[CharacterWindowTab.Skills] = CreateButton("Redistribuir magias", _character.Skills.Reset);
        footer.AddChild(_skinButton);
        footer.AddChild(CreateButton("Trocar personagem", () => CharacterSwitchRequested?.Invoke()));
        foreach (var resetButton in _resetButtons.Values)
        {
            footer.AddChild(resetButton);
        }

        return footer;
    }

    private static Label CreateSectionTitle(string text)
    {
        var titleLabel = new Label { Text = text, Modulate = SectionTitleColor };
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

        _titleLabel.Text = $"{_character.Name}  •  {_character.Class.Name}  •  Nível {_character.Level}";
        _experienceLabel.Text = $"Experiência {_character.Experience:N0} / {_character.ExperienceToNextLevel:N0}";
        _skinButton.Text = $"Aparência: {_character.Skin.Name}";
        _attributeList.Refresh();
        _statSheet.Refresh();
        _skillTreeBoard.Refresh();
        _buildBar.Refresh();
    }
}
