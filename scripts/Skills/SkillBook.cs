using ArpgBase.Combat;
using ArpgBase.Items;

namespace ArpgBase.Skills;

public sealed class SkillBook
{
    public const int PointsPerLevel = 1;
    public const int MaximumRank = 20;

    private const int InitialRankLimit = 5;
    private const int LevelsPerRankLimit = 3;

    private readonly Dictionary<string, SkillTreeNode> _nodesById;
    private readonly IReadOnlyList<PassiveDefinition> _passives;
    private readonly Dictionary<string, int> _maximumRanksByNode;
    private readonly Dictionary<string, int> _ranks;

    public SkillBook(
        IEnumerable<SkillTreeDefinition> trees,
        IReadOnlyList<PassiveDefinition> passives,
        IReadOnlyDictionary<string, int> savedRanks,
        int level)
    {
        _nodesById = trees.SelectMany(tree => tree.Nodes).ToDictionary(node => node.Id);
        _passives = passives.Where(passive => _nodesById.ContainsKey(passive.Id)).ToList();
        _maximumRanksByNode = _passives.ToDictionary(passive => passive.Id, passive => passive.MaximumRank);
        _ranks = [];
        Load(savedRanks, level);
    }

    public void Load(IReadOnlyDictionary<string, int> savedRanks, int level)
    {
        _ranks.Clear();
        var validRanks = savedRanks
            .Where(entry => _nodesById.TryGetValue(entry.Key, out var node) && level >= node.RequiredLevel);
        foreach (var (nodeId, rank) in validRanks)
        {
            _ranks[nodeId] = Math.Clamp(rank, 0, GetMaximumRank(nodeId));
        }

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

    public int GetMaximumRank(string nodeId) => _maximumRanksByNode.GetValueOrDefault(nodeId, MaximumRank);

    public int GetRankLimit(SkillTreeNode node, int level) => Math.Min(GetRankLimit(level), GetMaximumRank(node.Id));

    public SkillTreeNode GetNode(string nodeId) => _nodesById[nodeId];

    public int CountAvailablePoints(int level) => Math.Max(0, PointsPerLevel * level - _ranks.Values.Sum());

    public bool IsUnlocked(SkillTreeNode node, int level)
    {
        return level >= node.RequiredLevel && (node.RequiredNodeId is null || GetRank(node.RequiredNodeId) > 0);
    }

    public bool TryInvest(SkillTreeNode node, int points, int level)
    {
        var currentRank = GetRank(node.Id);
        var investedPoints = Math.Min(points, Math.Min(CountAvailablePoints(level), GetRankLimit(node, level) - currentRank));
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
        return SumEffects(PassiveEffectQuery.ForKind(kind, element));
    }

    public float GetStatBonus(StatType stat) => SumEffects(PassiveEffectQuery.ForStat(stat));

    private float SumEffects(PassiveEffectQuery query)
    {
        var total = 0f;
        for (var passiveIndex = 0; passiveIndex < _passives.Count; passiveIndex++)
        {
            var passive = _passives[passiveIndex];
            var rank = GetRank(passive.Id);
            if (rank <= 0)
            {
                continue;
            }

            for (var effectIndex = 0; effectIndex < passive.Effects.Count; effectIndex++)
            {
                var effect = passive.Effects[effectIndex];
                if (query.Matches(effect))
                {
                    total += effect.CalculateValue(rank);
                }
            }
        }

        return total;
    }
}
