using ArpgBase.Combat;

namespace ArpgBase.Skills;

public sealed record SkillTreeNode(
    string Id,
    int Column,
    int Row,
    int RequiredLevel,
    string? RequiredNodeId);

public sealed record SkillTreeDefinition(
    string Id,
    string ClassId,
    string Name,
    string Description,
    Element Element,
    IReadOnlyList<SkillTreeNode> Nodes,
    ResourceDefinition? Resource = null);
