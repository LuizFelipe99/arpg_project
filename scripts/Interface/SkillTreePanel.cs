using ArpgBase.Core;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Interface;

public partial class SkillTreePanel : PanelContainer
{
    private static readonly Color DescriptionColor = new(0.68f, 0.65f, 0.75f);

    private readonly List<SkillTreeView> _treeViews = [];
    private readonly Dictionary<SkillTreeDefinition, Label> _titleLabelsByTree = [];

    [Export] private Label _pointsLabel = null!;
    [Export] private HBoxContainer _treeRow = null!;
    [Export] private Button _resetButton = null!;
    [Export] private Button _closeButton = null!;

    private Character _character = null!;

    public event Action<SkillDefinition>? AugmentsRequested;

    public void Initialize(Character character, GameCatalog catalog, SkillTooltip tooltip)
    {
        _character = character;
        var describer = new SkillDescriber(catalog, character);
        foreach (var tree in character.Skills.Trees)
        {
            AddTree(tree, catalog, describer, tooltip);
        }

        _resetButton.Pressed += character.Skills.Reset;
        _closeButton.Pressed += () => Visible = false;
        character.Changed += RefreshWhenVisible;
        VisibilityChanged += RefreshWhenVisible;
    }

    public override void _Input(InputEvent inputEvent)
    {
        var hoveredSkill = _treeViews
            .Select(treeView => treeView.HoveredSkill)
            .FirstOrDefault(skill => skill is not null);
        if (hoveredSkill is null || !IsVisibleInTree())
        {
            return;
        }

        for (var slotIndex = 0; slotIndex < SkillLoadout.SlotCount; slotIndex++)
        {
            if (inputEvent.IsActionPressed(SkillInput.Actions[slotIndex]))
            {
                _character.Skills.Assign(slotIndex, hoveredSkill);
                GetViewport().SetInputAsHandled();
                return;
            }
        }
    }

    private void AddTree(
        SkillTreeDefinition tree,
        GameCatalog catalog,
        SkillDescriber describer,
        SkillTooltip tooltip)
    {
        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 4);
        var titleLabel = new Label
        {
            Text = tree.Name,
            ThemeTypeVariation = "WindowTitle",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _titleLabelsByTree[tree] = titleLabel;
        column.AddChild(titleLabel);
        var descriptionLabel = new Label
        {
            Text = tree.Description,
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate = DescriptionColor
        };
        descriptionLabel.AddThemeFontSizeOverride("font_size", 13);
        column.AddChild(descriptionLabel);

        var treeView = new SkillTreeView();
        treeView.Initialize(tree, _character, catalog, describer, tooltip);
        treeView.AugmentsRequested += skill => AugmentsRequested?.Invoke(skill);
        _treeViews.Add(treeView);
        column.AddChild(treeView);
        _treeRow.AddChild(column);
    }

    private void RefreshWhenVisible()
    {
        if (!Visible)
        {
            return;
        }

        _pointsLabel.Text = $"Pontos de magia: {_character.Skills.AvailableSkillPoints}"
            + $"   •   Pontos de aprimoramento: {_character.Skills.AvailableAugmentPoints}";
        foreach (var (tree, titleLabel) in _titleLabelsByTree)
        {
            titleLabel.AddThemeColorOverride("font_color", _character.GetPalette(tree.Element).Main);
        }

        foreach (var treeView in _treeViews)
        {
            treeView.Refresh();
        }
    }
}
