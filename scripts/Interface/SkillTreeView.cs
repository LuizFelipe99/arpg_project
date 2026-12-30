using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Mobile;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Interface;

public partial class SkillTreeView : Control
{
    private const float NodeSize = 46f;
    private const float AugmentButtonSize = 20f;
    private const int PointsPerShiftClick = 5;

    private static readonly Vector2 Spacing = new(82f, 68f);
    private static readonly Vector2 Margin = new(8f, 4f);
    private static readonly Color InactiveLinkColor = InterfacePalette.Groove;

    private readonly Dictionary<SkillTreeNode, RankButton> _buttonsByNode = [];
    private readonly Dictionary<SkillDefinition, Button> _augmentButtonsBySkill = [];

    private SkillTreeDefinition _tree = null!;
    private Character _character = null!;
    private SkillDefinition? _hoveredSkill;
    private GameCatalog _catalog = null!;
    private SkillDescriber _describer = null!;
    private SkillTooltip _tooltip = null!;

    public event Action<SkillDefinition>? AugmentsRequested;

    public SkillDefinition? HoveredSkill => MobilePlatform.IsActive
        ? _buttonsByNode.Keys.Where(TouchInspection.IsInspecting).Select(node => _catalog.FindSkill(node.Id)).FirstOrDefault()
        : _hoveredSkill;

    public void Initialize(
        SkillTreeDefinition tree,
        Character character,
        GameCatalog catalog,
        SkillDescriber describer,
        SkillTooltip tooltip)
    {
        _tree = tree;
        _character = character;
        _catalog = catalog;
        _describer = describer;
        _tooltip = tooltip;
        foreach (var node in tree.Nodes)
        {
            AddNode(node);
        }

        var lastCell = new Vector2(tree.Nodes.Max(node => node.Column), tree.Nodes.Max(node => node.Row));
        CustomMinimumSize = lastCell * Spacing + Margin * 2f + new Vector2(NodeSize + AugmentButtonSize, NodeSize);
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
    }

    public void Refresh()
    {
        var accentColor = _character.GetPalette(_tree.Element).Main;
        foreach (var (node, button) in _buttonsByNode)
        {
            button.Refresh(new RankButtonState(
                _character.Skills.Book.GetRank(node.Id),
                _character.Skills.Book.GetMaximumRank(node.Id),
                _character.Skills.IsUnlocked(node),
                FindBadge(node),
                FindIconPath(node),
                accentColor,
                FindBonusRank(node)));
        }

        foreach (var (skill, augmentButton) in _augmentButtonsBySkill)
        {
            augmentButton.Disabled = !_character.Skills.IsLearned(skill.Id);
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        var activeColor = _character.GetPalette(_tree.Element).Main;
        foreach (var node in _tree.Nodes.Where(node => node.RequiredNodeId is not null))
        {
            var requiredNode = _tree.Nodes.Single(candidate => candidate.Id == node.RequiredNodeId);
            var isActive = _character.Skills.IsLearned(requiredNode.Id);
            var linkColor = isActive ? activeColor.Darkened(0.2f) : InactiveLinkColor;
            DrawLine(GetCenter(requiredNode), GetCenter(node), new Color(linkColor, 0.3f), 10f, true);
            DrawLine(GetCenter(requiredNode), GetCenter(node), linkColor, 4f, true);
        }
    }

    private static Vector2 GetPosition(SkillTreeNode node) => Margin + new Vector2(node.Column, node.Row) * Spacing;

    private static Vector2 GetCenter(SkillTreeNode node) => GetPosition(node) + Vector2.One * NodeSize / 2f;

    private int FindBonusRank(SkillTreeNode node)
    {
        return _catalog.FindSkill(node.Id) is { } skill ? _character.Skills.GetBonusRank(skill) : 0;
    }

    private string FindIconPath(SkillTreeNode node)
    {
        return _character.Skin.FindSkillIcon(
            _catalog.FindSkill(node.Id)?.IconPath ?? _catalog.GetPassive(node.Id).IconPath, _tree.Element);
    }

    private string FindBadge(SkillTreeNode node)
    {
        if (_character.Level < node.RequiredLevel)
        {
            return Localize($"Nv {node.RequiredLevel}");
        }

        return _character.Skills.IsLearned(node.Id) && _character.Skills.Loadout.FindSlot(node.Id) is { } slotIndex
            ? SkillInput.KeyNames[slotIndex]
            : string.Empty;
    }

    private void AddNode(SkillTreeNode node)
    {
        var skill = _catalog.FindSkill(node.Id);
        var button = new RankButton { Position = GetPosition(node) };
        button.Initialize(NodeSize, false);
        button.Pressed += () =>
        {
            if (TouchInspection.Confirms(node))
            {
                Invest(node);
            }
        };
        button.MouseEntered += () => Hover(button, node, skill);
        button.MouseExited += () => Leave(button);
        _buttonsByNode[node] = button;
        AddChild(button);
        if (skill is null || !_catalog.Augments.Any(augment => augment.SkillId == skill.Id))
        {
            return;
        }

        AddAugmentButton(node, skill);
    }

    private void AddAugmentButton(SkillTreeNode node, SkillDefinition skill)
    {
        var augmentButton = new Button
        {
            Text = "+",
            TooltipText = Localize("Aprimorar esta magia"),
            FocusMode = FocusModeEnum.None,
            Position = GetPosition(node) + new Vector2(NodeSize + 3f, 0f),
            Size = Vector2.One * AugmentButtonSize
        };
        augmentButton.AddThemeFontSizeOverride("font_size", 12);
        augmentButton.Pressed += () => AugmentsRequested?.Invoke(skill);
        _augmentButtonsBySkill[skill] = augmentButton;
        AddChild(augmentButton);
    }

    private void Invest(SkillTreeNode node)
    {
        _character.Skills.Invest(node, Input.IsKeyPressed(Key.Shift) ? PointsPerShiftClick : 1);
    }

    private void Hover(Control button, SkillTreeNode node, SkillDefinition? skill)
    {
        _hoveredSkill = skill;
        _tooltip.Track(button, () => DescribeNode(node, skill));
    }

    private void Leave(Control button)
    {
        _hoveredSkill = null;
        _tooltip.Release(button);
    }

    private string DescribeNode(SkillTreeNode node, SkillDefinition? skill)
    {
        var description = skill is null
            ? _describer.DescribePassive(_catalog.GetPassive(node.Id))
            : _describer.DescribeSkill(skill);
        return description + _describer.DescribeRequirement(node);
    }
}
