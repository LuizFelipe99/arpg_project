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
    private const int ScrollBarGap = 14;

    private static readonly Color ExperienceColor = new(1f, 1f, 1f, 0.6f);
    private static readonly Color SectionTitleColor = new(0.93f, 0.72f, 0.28f);

    private readonly Label _titleLabel = new() { ThemeTypeVariation = "WindowTitle" };
    private readonly Label _experienceLabel = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly CharacterAttributeList _attributeList = new();
    private readonly CharacterStatSheet _statSheet = new();
    private readonly SkillTreeBoard _skillTreeBoard = new();
    private readonly Button _skinButton = new() { ClipText = true };
    private readonly BuildBar _buildBar = new();

    private Character _character = null!;

    public event Action? CharacterSwitchRequested;
    public event Action<SkillDefinition>? AugmentsRequested;

    public void Initialize(Character character, GameCatalog catalog, SkillTooltip tooltip, Func<bool> isInTown)
    {
        _character = character;
        _buildBar.Initialize(character, isInTown);
        _attributeList.Initialize(character, catalog);
        _statSheet.Initialize(character);
        _skillTreeBoard.Initialize(character, catalog, tooltip);
        _skillTreeBoard.AugmentsRequested += skill => AugmentsRequested?.Invoke(skill);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 10);
        content.AddChild(CreateHeader());
        content.AddChild(new HSeparator());
        content.AddChild(CreateBody());
        content.AddChild(CreateFooter());
        AddChild(content);
        character.Changed += RefreshWhenVisible;
        VisibilityChanged += RefreshWhenVisible;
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

    private HBoxContainer CreateBody()
    {
        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", PageSpacing);
        var attributeColumn = new VBoxContainer { CustomMinimumSize = new Vector2(AttributeColumnWidth, 0f) };
        attributeColumn.AddThemeConstantOverride("separation", 10);
        attributeColumn.AddChild(CreateSectionTitle("Atributos"));
        attributeColumn.AddChild(_attributeList);
        attributeColumn.AddChild(CreateSectionTitle("Status"));
        var statScroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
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

    private HBoxContainer CreateFooter()
    {
        var footer = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        footer.AddThemeConstantOverride("separation", 10);
        _skinButton.CustomMinimumSize = new Vector2(190f, ButtonHeight);
        _skinButton.FocusMode = FocusModeEnum.None;
        _skinButton.Pressed += _character.WearNextSkin;
        footer.AddChild(_skinButton);
        footer.AddChild(CreateButton("Trocar personagem", () => CharacterSwitchRequested?.Invoke()));
        footer.AddChild(CreateButton("Redistribuir atributos", _character.ResetAttributes));
        footer.AddChild(CreateButton("Redistribuir magias", _character.Skills.Reset));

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
        _experienceLabel.Text = $"Experiência {_character.Experience:N0} / {_character.ExperienceToNextLevel:N0}"
            + DescribeRiftRecord();
        _skinButton.Text = $"Aparência: {_character.Skin.Name}";
        _attributeList.Refresh();
        _statSheet.Refresh();
        _skillTreeBoard.Refresh();
        _buildBar.Refresh();
    }

    private string DescribeRiftRecord()
    {
        var highestRiftLevel = _character.World.HighestRiftLevel;
        return highestRiftLevel > 0 ? $"  •  Maior Fenda: {highestRiftLevel}" : string.Empty;
    }
}
