namespace ArpgBase.Bestiary;

public sealed class BestiaryLog
{
    private readonly BestiaryRules _rules;
    private readonly HashSet<string> _knownIds;
    private readonly Dictionary<string, int> _kills;

    public BestiaryLog(BestiaryRules rules, IReadOnlyDictionary<string, int>? kills)
    {
        _rules = rules;
        _knownIds = rules.Entries.Select(entry => entry.EnemyId).ToHashSet();
        _kills = new Dictionary<string, int>(kills ?? new Dictionary<string, int>());
    }

    public event Action? Changed;

    public IReadOnlyDictionary<string, int> Kills => _kills;
    public int DiscoveredCount => _rules.Entries.Count(IsDiscovered);
    public int MasteredCount => _rules.Entries.Count(IsMastered);

    public int CountKills(BestiaryEntry entry) => _kills.GetValueOrDefault(entry.EnemyId);

    public bool IsDiscovered(BestiaryEntry entry) => CountKills(entry) > 0;

    public bool KnowsResistances(BestiaryEntry entry) => CountKills(entry) >= _rules.GetGoals(entry).Resistances;

    public bool IsMastered(BestiaryEntry entry) => CountKills(entry) >= _rules.GetGoals(entry).Mastery;

    public void RecordKill(string enemyId)
    {
        if (!_knownIds.Contains(enemyId))
        {
            return;
        }

        _kills[enemyId] = Math.Min(_kills.GetValueOrDefault(enemyId), int.MaxValue - 1) + 1;
        Changed?.Invoke();
    }
}
