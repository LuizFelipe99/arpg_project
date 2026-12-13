namespace ArpgBase.Skills;

public sealed class AugmentBook
{
    public const int PointsPerLevel = 1;

    private readonly IReadOnlyList<AugmentDefinition> _definitions;
    private readonly Dictionary<int, AugmentTier> _tiers;
    private readonly Dictionary<string, int> _ranks;

    public AugmentBook(
        IReadOnlyList<AugmentDefinition> definitions,
        IReadOnlyList<AugmentTier> tiers,
        IReadOnlyDictionary<string, int> savedRanks,
        int level)
    {
        _definitions = definitions;
        _tiers = tiers.ToDictionary(tier => tier.Tier);
        _ranks = [];
        Load(savedRanks, level);
    }

    public void Load(IReadOnlyDictionary<string, int> savedRanks, int level)
    {
        _ranks.Clear();
        foreach (var augment in _definitions.Where(augment => savedRanks.ContainsKey(augment.Id)))
        {
            _ranks[augment.Id] = Math.Clamp(savedRanks[augment.Id], 0, GetTier(augment).GetRankLimit(level));
        }
    }

    public IReadOnlyDictionary<string, int> Ranks => _ranks;

    public AugmentTier GetTier(AugmentDefinition augment) => _tiers[augment.Tier];

    public int GetRank(AugmentDefinition augment) => _ranks.GetValueOrDefault(augment.Id);

    public int CountAvailablePoints(int level) => Math.Max(0, PointsPerLevel * level - _ranks.Values.Sum());

    public int CountInvestedPoints(SkillDefinition skill) => FindBySkill(skill).Sum(GetRank);

    public IEnumerable<AugmentDefinition> FindBySkill(SkillDefinition skill)
    {
        return _definitions.Where(augment => augment.SkillId == skill.Id);
    }

    public AugmentDefinition? FindActivePath(SkillDefinition skill)
    {
        return FindBySkill(skill).FirstOrDefault(augment => augment.Transformation is not null && GetRank(augment) > 0);
    }

    public AugmentDefinition GetPath(AugmentDefinition augment)
    {
        return augment.Transformation is not null
            ? augment
            : FindInBranch(augment).Single(candidate => candidate.Transformation is not null);
    }

    public bool IsUnlocked(AugmentDefinition augment)
    {
        return augment.Tier == 0 || GetRank(FindPrevious(augment)) > 0;
    }

    public bool HasRoom(AugmentDefinition augment, int level)
    {
        return IsUnlocked(augment) && GetRank(augment) < GetTier(augment).GetRankLimit(level);
    }

    public AugmentDefinition FindPrevious(AugmentDefinition augment)
    {
        return FindInBranch(augment).Single(candidate => candidate.Tier == augment.Tier - 1);
    }

    public bool TryInvest(AugmentDefinition augment, int level)
    {
        if (!HasRoom(augment, level))
        {
            return false;
        }

        if (augment.Transformation is not null)
        {
            AbandonOtherPaths(augment);
        }

        if (CountAvailablePoints(level) == 0)
        {
            return false;
        }

        _ranks[augment.Id] = GetRank(augment) + 1;
        return true;
    }

    public void Reset()
    {
        _ranks.Clear();
    }

    public void Reset(SkillDefinition skill)
    {
        foreach (var augment in FindBySkill(skill))
        {
            _ranks.Remove(augment.Id);
        }
    }

    public Dictionary<SkillModifier, float> SumModifiers(SkillDefinition skill)
    {
        return FindBySkill(skill)
            .SelectMany(augment => augment.Effects.Select(effect =>
                (effect.Modifier, Value: effect.ValuePerRank * GetRank(augment))))
            .GroupBy(bonus => bonus.Modifier)
            .ToDictionary(group => group.Key, group => group.Sum(bonus => bonus.Value));
    }

    private IEnumerable<AugmentDefinition> FindInBranch(AugmentDefinition augment)
    {
        return _definitions.Where(candidate =>
            candidate.SkillId == augment.SkillId && candidate.Branch == augment.Branch);
    }

    private void AbandonOtherPaths(AugmentDefinition chosenPath)
    {
        var abandonedAugments = _definitions.Where(augment =>
            augment.SkillId == chosenPath.SkillId && augment.Branch != chosenPath.Branch && augment.Tier > 0);
        foreach (var augment in abandonedAugments)
        {
            _ranks.Remove(augment.Id);
        }
    }
}
