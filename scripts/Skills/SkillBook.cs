using ArpgBase.Combat;
using ArpgBase.Items;

namespace ArpgBase.Skills;

public sealed class SkillBook
{
    public const int PointsPerLevel = 2;
    public const int MaximumRank = 20;

    private const int InitialRankLimit = 5;
    private const int LevelsPerRankLimit = 3;

    private readonly Dictionary<string, SkillTreeNode> _nodesById;
    private readonly IReadOnlyList<PassiveDefinition> _passives;
    private readonly Dictionary<string, int> _ranks;

    public SkillBook(
        IEnumerable<SkillTreeDefinition> trees,
        IReadOnlyList<PassiveDefinition> passives,
        IReadOnlyDictionary<string, int> savedRanks,
        int level)
    {
        _nodesById = trees.SelectMany(tree => tree.Nodes).ToDictionary(node => node.Id);
        _passives = passives.Where(passive => _nodesById.ContainsKey(passive.Id)).ToList();
        _ranks = savedRanks
            .Where(entry => _nodesById.ContainsKey(entry.Key))
            .ToDictionary(entry => entry.Key, entry => Math.Clamp(entry.Value, 0, MaximumRank));
        var isOverLimit = _ranks.Values.Any(rank => rank > GetRankLimit(level));
        if (isOverLimit || _ranks.Values.Sum() > PointsPerLevel * level)
        {
            _ranks.Clear();
        }
    }

    public IReadOnlyDictionary<string, int> Ranks => _ranks;

    public static int GetRankLimit(int level)
    {
        return Math.Min(MaximumRank, InitialRankLimit + level / LevelsPerRankLimit);
    }

    public static int GetLevelForRank(int rank)
    {
        return Math.Max(1, (rank - InitialRankLimit) * LevelsPerRankLimit);
    }

    public int GetRank(string nodeId) => _ranks.GetValueOrDefault(nodeId);

    public SkillTreeNode GetNode(string nodeId) => _nodesById[nodeId];

    public int CountAvailablePoints(int level) => Math.Max(0, PointsPerLevel * level - _ranks.Values.Sum());

    public bool IsUnlocked(SkillTreeNode node, int level)
    {
        return level >= node.RequiredLevel && (node.RequiredNodeId is null || GetRank(node.RequiredNodeId) > 0);
    }

    public bool TryInvest(SkillTreeNode node, int points, int level)
    {
        var currentRank = GetRank(node.Id);
        var investedPoints = Math.Min(points, Math.Min(CountAvailablePoints(level), GetRankLimit(level) - currentRank));
        if (investedPoints <= 0 || !IsUnlocked(node, level))
        {
            return false;
        }

        _ranks[node.Id] = currentRank + investedPoints;
        return true;
    }

    public void Reset()
    {
        _ranks.Clear();
    }

    public float GetPassiveBonus(PassiveEffectKind kind, Element? element = null)
    {
        return SumEffects(effect => effect.Kind == kind && effect.Element == element);
    }

    public float GetStatBonus(StatType stat) => SumEffects(effect => effect.Stat == stat);

    private float SumEffects(Func<PassiveEffect, bool> isRelevant)
    {
        return _passives.Sum(passive =>
            GetRank(passive.Id) * passive.Effects.Where(isRelevant).Sum(effect => effect.ValuePerRank));
    }
}
