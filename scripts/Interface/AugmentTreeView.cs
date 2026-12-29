using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Mobile;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Interface;

public partial class AugmentTreeView : Control
{
    private const float MinorNodeSize = 60f;
    private const float MasteryNodeSize = 78f;
    private const float SkillIconSize = 92f;
    private const int CurveSegments = 18;

    private const int PathNameFontSize = 16;
    private const float PathNameWidth = 220f;
    private const float PathNameBaseline = 22f;

    private static readonly Vector2 RootPosition = new(330f, 378f);

    private static readonly BranchLayout[] FourBranchLayouts =
    [
        new(new Vector2(170f, 350f), new Vector2(90f, 216f), [new Vector2(45f, 84f), new Vector2(135f, 84f)]),
        new(new Vector2(270f, 296f), new Vector2(250f, 194f), [new Vector2(205f, 84f), new Vector2(295f, 84f)]),
        new(new Vector2(390f, 296f), new Vector2(410f, 194f), [new Vector2(365f, 84f), new Vector2(455f, 84f)]),
        new(new Vector2(490f, 350f), new Vector2(570f, 216f), [new Vector2(525f, 84f), new Vector2(615f, 84f)])
    ];

    private static readonly BranchLayout[] BranchLayouts =
    [
        new(new Vector2(196f, 344f), new Vector2(110f, 216f), [new Vector2(60f, 84f), new Vector2(160f, 84f)]),
        new(new Vector2(330f, 290f), new Vector2(330f, 194f), [new Vector2(280f, 84f), new Vector2(380f, 84f)]),
        new(new Vector2(464f, 344f), new Vector2(550f, 216f), [new Vector2(500f, 84f), new Vector2(600f, 84f)])
    ];

    private static readonly Color InactiveNameColor = InterfacePalette.Muted;
    private static readonly Color InactiveLinkColor = InterfacePalette.Groove;
    private static readonly Color RootBackgroundColor = InterfacePalette.Night;

    private readonly Dictionary<AugmentDefinition, RankButton> _buttonsByAugment = [];

    private Character _character = null!;
    private SkillDescriber _describer = null!;
    private SkillTooltip _tooltip = null!;
    private SkillDefinition? _skill;
    private BranchLayout[] _layouts = BranchLayouts;

    public void Initialize(Character character, GameCatalog catalog, SkillTooltip tooltip)
    {
        _character = character;
        _tooltip = tooltip;
        _describer = new SkillDescriber(catalog, character);
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public void ShowSkill(SkillDefinition skill)
    {
        _skill = skill;
        foreach (var button in _buttonsByAugment.Values)
        {
            _tooltip.Release(button);
            button.QueueFree();
        }

        _buttonsByAugment.Clear();
        var branchCount = _character.Skills.Augments.FindBySkill(skill).Select(augment => augment.Branch).Distinct().Count();
        _layouts = branchCount > BranchLayouts.Length ? FourBranchLayouts : BranchLayouts;
        foreach (var augment in _character.Skills.Augments.FindBySkill(skill))
        {
            AddNode(augment);
        }

        Refresh();
    }

    public void Refresh()
    {
        var augments = _character.Skills.Augments;
        foreach (var (augment, button) in _buttonsByAugment)
        {
            button.Refresh(new RankButtonState(
                augments.GetRank(augment),
                augments.GetTier(augment).MaximumRank,
                augments.GetRank(augment) > 0 || augments.HasRoom(augment, _character.Level),
                FindLevelBadge(augment),
                augment.IconPath,
                _character.GetPalette(_skill!.Element).Main));
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_skill is null)
        {
            return;
        }

        var accentColor = _character.GetPalette(_skill.Element).Main;
        foreach (var augment in _buttonsByAugment.Keys)
        {
            DrawLink(augment, accentColor);
            DrawPathName(augment, accentColor);
        }

        var iconArea = new Rect2(RootPosition - Vector2.One * SkillIconSize / 2f, Vector2.One * SkillIconSize);
        DrawCircle(RootPosition, SkillIconSize * 0.76f, RootBackgroundColor, antialiased: true);
        DrawArc(RootPosition, SkillIconSize * 0.76f, 0f, Mathf.Tau, 64, accentColor, 4f, true);
        DrawTextureRect(GD.Load<Texture2D>(_character.Skin.FindSkillIcon(_skill.IconPath, _skill.Element)), iconArea, false);
    }

    private string FindLevelBadge(AugmentDefinition augment)
    {
        var augments = _character.Skills.Augments;
        return augments.GetTier(augment).FindLevelForNextRank(augments.GetRank(augment)) is { } requiredLevel
            && requiredLevel > _character.Level
                ? Localize($"Nv {requiredLevel}")
                : string.Empty;
    }

    private Vector2 GetNodePosition(AugmentDefinition augment)
    {
        var layout = _layouts[augment.Branch];
        return augment.Tier switch
        {
            0 => layout.Root,
            1 => layout.Path,
            _ => layout.Amplifiers[augment.Lane]
        };
    }

    private void DrawPathName(AugmentDefinition augment, Color accentColor)
    {
        if (augment.Transformation is null)
        {
            return;
        }

        var isActive = _character.Skills.Augments.GetRank(augment) > 0;
        var nameWidth = PathNameWidth * BranchLayouts.Length / _layouts.Length;
        var position = new Vector2(GetNodePosition(augment).X - nameWidth / 2f, PathNameBaseline);
        DrawString(
            ThemeDB.FallbackFont,
            position,
            augment.Name,
            HorizontalAlignment.Center,
            nameWidth,
            PathNameFontSize,
            isActive ? accentColor : InactiveNameColor);
    }

    private void DrawLink(AugmentDefinition augment, Color accentColor)
    {
        var destination = GetNodePosition(augment);
        var origin = augment.Tier == 0
            ? RootPosition
            : GetNodePosition(_character.Skills.Augments.FindPrevious(augment));
        var isActive = _character.Skills.Augments.GetRank(augment) > 0;
        var bend = (destination - origin).Orthogonal() * 0.16f * (augment.Branch - (_layouts.Length - 1) / 2f);
        var points = new Vector2[CurveSegments + 1];
        for (var pointIndex = 0; pointIndex <= CurveSegments; pointIndex++)
        {
            var progress = (float)pointIndex / CurveSegments;
            points[pointIndex] = origin.Lerp(destination, progress) + bend * Mathf.Sin(progress * Mathf.Pi);
        }

        DrawPolyline(points, new Color(isActive ? accentColor : InactiveLinkColor, 0.3f), 16f, true);
        DrawPolyline(points, isActive ? accentColor : InactiveLinkColor, 5f, true);
    }

    private void AddNode(AugmentDefinition augment)
    {
        var size = augment.Transformation is not null ? MasteryNodeSize : MinorNodeSize;
        var button = new RankButton
        {
            Position = GetNodePosition(augment) - Vector2.One * size / 2f
        };
        button.Initialize(size, true);
        button.Pressed += () =>
        {
            if (TouchInspection.Confirms(augment))
            {
                _character.Skills.Invest(augment);
            }
        };
        button.MouseEntered += () => _tooltip.Track(button, () => _describer.DescribeAugment(augment));
        button.MouseExited += () => _tooltip.Release(button);
        _buttonsByAugment[augment] = button;
        AddChild(button);
    }

    private sealed record BranchLayout(Vector2 Root, Vector2 Path, Vector2[] Amplifiers);
}
