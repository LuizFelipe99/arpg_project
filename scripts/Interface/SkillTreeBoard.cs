using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Mobile;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Interface;

public partial class SkillTreeBoard : VBoxContainer
{
    private const float AccessLabelHeight = 40f;

    private static string UsageText => Localize("Clique investe 1, Shift + clique investe 5. 1 a 4 sobre a magia define o atalho.");

    private const float StyleTextWidth = 700f;
    private const float StyleTextLightening = 0.35f;

    private static readonly Color DescriptionColor = InterfacePalette.Muted;
    private static readonly Color LockColor = new(0.85f, 0.55f, 0.45f);
    private static readonly Color ChoiceColor = new(0.55f, 0.85f, 0.6f);

    private readonly List<SkillTreeView> _treeViews = [];
    private readonly Dictionary<SkillTreeDefinition, Label> _titleLabelsByTree = [];
    private readonly Dictionary<SkillTreeDefinition, Label> _accessLabelsByTree = [];
    private readonly HBoxContainer _treeRow = new() { SizeFlagsVertical = SizeFlags.ExpandFill };

    private Character _character = null!;

    public event Action<SkillDefinition>? AugmentsRequested;

    public void Initialize(Character character, GameCatalog catalog, SkillTooltip tooltip)
    {
        _character = character;
        AddThemeConstantOverride("separation", 4);
        _treeRow.AddThemeConstantOverride("separation", 10);
        AddChild(CreateStyleLabel(catalog));
        AddChild(_treeRow);
        var describer = new SkillDescriber(catalog, character);
        foreach (var tree in character.Skills.Trees)
        {
            AddTree(tree, catalog, describer, tooltip);
        }

        if (MobilePlatform.IsActive)
        {
            AddShortcutRow();
            return;
        }

        var usageLabel = new Label
        {
            Text = UsageText,
            Modulate = new Color(1f, 1f, 1f, 0.55f),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        usageLabel.AddThemeFontSizeOverride("font_size", 11);
        AddChild(usageLabel);
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (FindHoveredSkill() is not { } hoveredSkill || !IsVisibleInTree())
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

    private SkillDefinition? FindHoveredSkill()
    {
        return _treeViews.Select(treeView => treeView.HoveredSkill).FirstOrDefault(skill => skill is not null);
    }

    private void AddShortcutRow()
    {
        var shortcutRow = new SkillShortcutRow();
        shortcutRow.Initialize(slotIndex =>
        {
            if (FindHoveredSkill() is { } skill)
            {
                _character.Skills.Assign(slotIndex, skill);
            }
        });
        AddChild(shortcutRow);
    }

    public void Refresh()
    {
        foreach (var (tree, titleLabel) in _titleLabelsByTree)
        {
            titleLabel.AddThemeColorOverride("font_color", _character.GetPalette(tree.Element).Main);
        }

        foreach (var (tree, accessLabel) in _accessLabelsByTree)
        {
            RefreshAccess(tree, accessLabel);
        }

        foreach (var treeView in _treeViews)
        {
            treeView.Refresh();
        }
    }

    private void RefreshAccess(SkillTreeDefinition tree, Label accessLabel)
    {
        var lockText = _character.Skills.Access.DescribeLock(tree);
        var choiceText = _character.Skills.Access.DescribeChoice(tree);
        accessLabel.Text = lockText ?? choiceText ?? string.Empty;
        accessLabel.AddThemeColorOverride("font_color", lockText is null ? ChoiceColor : LockColor);
    }

    private Label CreateStyleLabel(GameCatalog catalog)
    {
        var style = catalog.GetCombatStyle(_character.Class);
        var styleLabel = new Label
        {
            Text = $"{style.Name}: {style.Description}",
            Modulate = new Color(style.ColorHex).Lightened(StyleTextLightening),
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(StyleTextWidth, 0f)
        };
        styleLabel.AddThemeFontSizeOverride("font_size", 12);
        return styleLabel;
    }

    private void AddTree(
        SkillTreeDefinition tree,
        GameCatalog catalog,
        SkillDescriber describer,
        SkillTooltip tooltip)
    {
        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 2);
        var titleLabel = new Label
        {
            Text = tree.Name,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        titleLabel.AddThemeFontSizeOverride("font_size", 18);
        _titleLabelsByTree[tree] = titleLabel;
        column.AddChild(titleLabel);
        var descriptionLabel = new Label
        {
            Text = tree.Description,
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate = DescriptionColor,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(200f, 0f)
        };
        descriptionLabel.AddThemeFontSizeOverride("font_size", 12);
        column.AddChild(descriptionLabel);
        var accessLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(200f, AccessLabelHeight)
        };
        accessLabel.AddThemeFontSizeOverride("font_size", 11);
        _accessLabelsByTree[tree] = accessLabel;
        column.AddChild(accessLabel);

        var treeView = new SkillTreeView();
        treeView.Initialize(tree, _character, catalog, describer, tooltip);
        treeView.AugmentsRequested += skill => AugmentsRequested?.Invoke(skill);
        _treeViews.Add(treeView);
        column.AddChild(treeView);
        _treeRow.AddChild(column);
    }
}
