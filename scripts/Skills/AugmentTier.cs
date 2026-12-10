namespace ArpgBase.Skills;

public sealed record AugmentTier(int Tier, IReadOnlyList<int> RequiredLevels)
{
    public int MaximumRank => RequiredLevels.Count;

    public int GetRankLimit(int level) => RequiredLevels.Count(requiredLevel => level >= requiredLevel);

    public int? FindLevelForNextRank(int rank) => rank < MaximumRank ? RequiredLevels[rank] : null;
}
