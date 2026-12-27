using ArpgBase.Core;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Interface;

public partial class AugmentPanel : PanelContainer
{
    [Export] private Label _titleLabel = null!;
    [Export] private Label _pointsLabel = null!;
    [Export] private AugmentTreeView _treeView = null!;
    [Export] private RichTextLabel _summaryLabel = null!;
    [Export] private Button _resetButton = null!;
    [Export] private Button _backButton = null!;

    private Character _character = null!;
    private SkillDescriber _describer = null!;
    private SkillDefinition? _skill;

    public event Action? BackRequested;

    public void Initialize(Character character, GameCatalog catalog, SkillTooltip tooltip)
    {
        _character = character;
        _describer = new SkillDescriber(catalog, character);
        _treeView.Initialize(character, catalog, tooltip);
        _resetButton.Pressed += ResetAugments;
        _backButton.Pressed += () => BackRequested?.Invoke();
        character.Changed += new FrameRefresh(this, RefreshWhenVisible).Request;
    }

    public void Open(SkillDefinition skill)
    {
        _skill = skill;
        _titleLabel.Text = skill.Name;
        _treeView.ShowSkill(skill);
        Visible = true;
        RefreshWhenVisible();
    }

    private void ResetAugments()
    {
        if (_skill is null)
        {
            return;
        }

        _character.Skills.ResetAugments(_skill);
    }

    private void RefreshWhenVisible()
    {
        if (!Visible || _skill is null)
        {
            return;
        }

        _pointsLabel.Text = Localize($"Pontos de aprimoramento: {_character.Skills.AvailableAugmentPoints} de {_character.Skills.EarnedAugmentPoints}"
            + $"   •   Nesta magia: {_character.Skills.Augments.CountInvestedPoints(_skill)}"
            + $"   •   Caminhos: {_character.Skills.Augments.FindActivePaths(_skill).Count}/{TransformationRules.MaximumActivePaths}");
        _summaryLabel.Text = _describer.DescribeSkill(_skill);
        _treeView.Refresh();
    }
}
