namespace ArpgBase.Paragon;

public enum ParagonEffect
{
    SpawnChance,
    Rarity,
    Intensity,
    Reward
}

public sealed record ParagonNode(
    string Id,
    string Name,
    string? MechanicId,
    ParagonEffect Effect,
    float ValuePerRank,
    int MaximumRank,
    int Column,
    int Row,
    IReadOnlyList<string> RequiredNodeIds,
    string Description,
    string IconPath)
{
    public bool IsRoot => RequiredNodeIds.Count == 0;

    public bool Affects(string mechanicId) => MechanicId is null || MechanicId == mechanicId;

    public string DescribeValue(int rank) => Description.Replace("{value}", $"{ValuePerRank * rank:P0}");
}

public sealed record ParagonRules(
    string TreeName,
    int MaximumLevel,
    int PointsPerLevel,
    float BaseExperience,
    float ExperienceGrowthPerLevel,
    IReadOnlyList<ParagonNode> Nodes)
{
    public float CalculateExperienceToNextLevel(int paragonLevel)
    {
        return BaseExperience * (1f + ExperienceGrowthPerLevel * paragonLevel);
    }

    public ParagonNode? FindNode(string nodeId) => Nodes.FirstOrDefault(node => node.Id == nodeId);
}
