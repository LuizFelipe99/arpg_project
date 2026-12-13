using ArpgBase.Players;

namespace ArpgBase.Persistence;

public sealed record CharacterBuildSave
{
    public string Name { get; init; } = "Build";
    public Dictionary<string, int> SkillRanks { get; init; } = [];
    public Dictionary<string, int> AugmentRanks { get; init; } = [];
    public Dictionary<CharacterAttribute, int> AttributePoints { get; init; } = [];
    public List<string?> SkillSlots { get; init; } = [];
}
