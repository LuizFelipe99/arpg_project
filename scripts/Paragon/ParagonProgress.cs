namespace ArpgBase.Paragon;

public sealed class ParagonProgress
{
    private readonly ParagonRules _rules;
    private readonly Dictionary<string, int> _ranks;

    public ParagonProgress(ParagonRules rules, int level, float experience, IReadOnlyDictionary<string, int> ranks)
    {
        _rules = rules;
        Level = Math.Clamp(level, 0, rules.MaximumLevel);
        Experience = IsAtMaximumLevel ? 0f : Math.Max(0f, experience);
        _ranks = KeepKnownRanks(ranks);
        if (!IsAllocationValid())
        {
            _ranks.Clear();
        }
    }

    public event Action? Changed;
    public event Action? LeveledUp;

    public ParagonRules Rules => _rules;
    public int Level { get; private set; }
    public float Experience { get; private set; }
    public IReadOnlyDictionary<string, int> Ranks => _ranks;
    public bool IsAtMaximumLevel => Level >= _rules.MaximumLevel;
    public float ExperienceToNextLevel => _rules.CalculateExperienceToNextLevel(Level);
    public float ExperienceRatio => IsAtMaximumLevel ? 1f : Experience / ExperienceToNextLevel;
    public int SpentPoints => _ranks.Values.Sum();
    public int AvailablePoints => Level * _rules.PointsPerLevel - SpentPoints;

    public void GainExperience(float amount)
    {
        if (IsAtMaximumLevel || amount <= 0f)
        {
            return;
        }

        var previousLevel = Level;
        Experience += amount;
        while (!IsAtMaximumLevel && Experience >= ExperienceToNextLevel)
        {
            Experience -= ExperienceToNextLevel;
            Level++;
        }

        if (IsAtMaximumLevel)
        {
            Experience = 0f;
        }

        Changed?.Invoke();
        if (Level > previousLevel)
        {
            LeveledUp?.Invoke();
        }
    }

    public void Synchronize(int level, float experience)
    {
        if (Level == level && Experience.Equals(experience))
        {
            return;
        }

        var hasLeveledUp = level > Level;
        Level = Math.Clamp(level, 0, _rules.MaximumLevel);
        Experience = experience;
        Changed?.Invoke();
        if (hasLeveledUp)
        {
            LeveledUp?.Invoke();
        }
    }

    public int GetRank(ParagonNode node) => _ranks.GetValueOrDefault(node.Id);

    public bool IsReachable(ParagonNode node)
    {
        return node.IsRoot || node.RequiredNodeIds.Any(requiredNodeId => _ranks.GetValueOrDefault(requiredNodeId) > 0);
    }

    public bool CanInvest(ParagonNode node)
    {
        return AvailablePoints > 0 && GetRank(node) < node.MaximumRank && IsReachable(node);
    }

    public bool HasInvestableNode() => _rules.Nodes.Any(CanInvest);

    public void Invest(ParagonNode node, int points)
    {
        var investedPoints = Math.Min(points, Math.Min(AvailablePoints, node.MaximumRank - GetRank(node)));
        if (investedPoints <= 0 || !IsReachable(node))
        {
            return;
        }

        _ranks[node.Id] = GetRank(node) + investedPoints;
        Changed?.Invoke();
    }

    public void Reset()
    {
        if (_ranks.Count == 0)
        {
            return;
        }

        _ranks.Clear();
        Changed?.Invoke();
    }

    public MechanicBoost FindBoost(string mechanicId)
    {
        return _rules.Nodes
            .Where(node => node.Affects(mechanicId) && GetRank(node) > 0)
            .Aggregate(MechanicBoost.None, (boost, node) => boost.Add(node.Effect, node.ValuePerRank * GetRank(node)));
    }

    private Dictionary<string, int> KeepKnownRanks(IReadOnlyDictionary<string, int> savedRanks)
    {
        return savedRanks
            .Select(entry => (Node: _rules.FindNode(entry.Key), entry.Value))
            .Where(entry => entry.Node is not null && entry.Value > 0)
            .ToDictionary(entry => entry.Node!.Id, entry => Math.Min(entry.Value, entry.Node!.MaximumRank));
    }

    private bool IsAllocationValid()
    {
        var investedNodes = _rules.Nodes.Where(node => GetRank(node) > 0);
        return AvailablePoints >= 0 && investedNodes.All(IsReachable);
    }
}
