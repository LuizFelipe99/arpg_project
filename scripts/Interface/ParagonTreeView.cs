using ArpgBase.Interface.Theming;
using ArpgBase.Mobile;
using ArpgBase.Paragon;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Interface;

public partial class ParagonTreeView : Control
{
    private const float NodeSize = 40f;
    private const float KeystoneSize = 48f;
    private const float IconMargin = 3f;
    private const int PointsPerShiftClick = 5;

    private const string MutedColor = InterfacePalette.MutedHex;
    private const string HighlightColor = "f2d48a";
    private const string NextRankColor = "8be39a";
    private const string WarningColor = "ff7a6b";

    private static readonly Vector2 Spacing = new(60f, 56f);
    private static readonly Vector2 Margin = new(10f, 6f);
    private static readonly Color OriginColor = new("d6c2ff");
    private static readonly Color InactiveLinkColor = InterfacePalette.Groove;

    private readonly Dictionary<ParagonNode, RankButton> _buttonsByNode = [];
    private readonly Dictionary<string, MapMechanicDefinition> _mechanicsById = [];

    private Character _character = null!;
    private SkillTooltip _tooltip = null!;

    private ParagonProgress Progress => _character.Paragon;

    public void Initialize(Character character, IReadOnlyList<MapMechanicDefinition> mechanics, SkillTooltip tooltip)
    {
        _character = character;
        _tooltip = tooltip;
        foreach (var mechanic in mechanics)
        {
            _mechanicsById[mechanic.Id] = mechanic;
        }

        foreach (var node in Progress.Rules.Nodes)
        {
            AddNode(node);
        }

        var lastCell = new Vector2(Progress.Rules.Nodes.Max(node => node.Column), Progress.Rules.Nodes.Max(node => node.Row));
        CustomMinimumSize = lastCell * Spacing + Margin * 2f + Vector2.One * KeystoneSize;
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
    }

    public void Refresh()
    {
        foreach (var (node, button) in _buttonsByNode)
        {
            button.Refresh(new RankButtonState(
                Progress.GetRank(node),
                node.MaximumRank,
                _character.IsAtMaximumLevel && Progress.IsReachable(node),
                string.Empty,
                node.IconPath,
                FindColor(node)));
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var node in Progress.Rules.Nodes)
        {
            foreach (var requiredNode in node.RequiredNodeIds.Select(Progress.Rules.FindNode).OfType<ParagonNode>())
            {
                DrawLink(requiredNode, node);
            }
        }
    }

    private void DrawLink(ParagonNode requiredNode, ParagonNode node)
    {
        var isActive = Progress.GetRank(requiredNode) > 0;
        var linkColor = isActive ? FindColor(node).Darkened(0.2f) : InactiveLinkColor;
        DrawLine(GetCenter(requiredNode), GetCenter(node), new Color(linkColor, 0.3f), 9f, true);
        DrawLine(GetCenter(requiredNode), GetCenter(node), linkColor, 3f, true);
    }

    private static bool IsKeystone(ParagonNode node) => node.MaximumRank == 1 && !node.IsRoot;

    private static float FindSize(ParagonNode node) => IsKeystone(node) ? KeystoneSize : NodeSize;

    private static Vector2 GetCenter(ParagonNode node)
    {
        return Margin + Vector2.One * KeystoneSize / 2f + new Vector2(node.Column, node.Row) * Spacing;
    }

    private static Vector2 GetPosition(ParagonNode node) => GetCenter(node) - Vector2.One * FindSize(node) / 2f;

    private Color FindColor(ParagonNode node)
    {
        return node.MechanicId is { } mechanicId && _mechanicsById.TryGetValue(mechanicId, out var mechanic)
            ? Color.FromHtml(mechanic.ColorHex)
            : OriginColor;
    }

    private void AddNode(ParagonNode node)
    {
        var button = new RankButton { Position = GetPosition(node) };
        button.Initialize(FindSize(node), true, IconMargin);
        button.Pressed += () =>
        {
            if (TouchInspection.Confirms(node))
            {
                Invest(node);
            }
        };
        button.MouseEntered += () => _tooltip.Track(button, () => Describe(node));
        button.MouseExited += () => _tooltip.Release(button);
        _buttonsByNode[node] = button;
        AddChild(button);
    }

    private void Invest(ParagonNode node)
    {
        if (!_character.IsAtMaximumLevel)
        {
            return;
        }

        Progress.Invest(node, Input.IsKeyPressed(Key.Shift) ? PointsPerShiftClick : 1);
    }

    private string Describe(ParagonNode node)
    {
        var rank = Progress.GetRank(node);
        var lines = new List<string>
        {
            $"[color=#{FindColor(node).ToHtml(false)}]{node.Name}[/color]",
            $"[color=#{MutedColor}]{DescribeTarget(node)}  •  {rank}/{node.MaximumRank}[/color]",
            $"[color=#{HighlightColor}]{node.DescribeValue(Math.Max(1, rank))}[/color]"
        };
        if (rank > 0 && rank < node.MaximumRank)
        {
            lines.Add(Localize($"[color=#{NextRankColor}]Próximo ponto: {node.DescribeValue(rank + 1)}[/color]"));
        }

        if (DescribeLock(node) is { } lockText)
        {
            lines.Add($"[color=#{WarningColor}]{lockText}[/color]");
        }

        return string.Join("\n", lines);
    }

    private string DescribeTarget(ParagonNode node)
    {
        return node.MechanicId is { } mechanicId && _mechanicsById.TryGetValue(mechanicId, out var mechanic)
            ? mechanic.Name
            : Localize("Todas as mecânicas");
    }

    private string? DescribeLock(ParagonNode node)
    {
        if (!_character.IsAtMaximumLevel)
        {
            return Localize($"Libera no nível {Character.MaximumLevel}");
        }

        if (Progress.IsReachable(node))
        {
            return null;
        }

        var requiredNames = node.RequiredNodeIds
            .Select(Progress.Rules.FindNode)
            .OfType<ParagonNode>()
            .Select(requiredNode => requiredNode.Name);
        return Localize($"Exige 1 ponto em {string.Join(Localize(" ou "), requiredNames)}");
    }
}
