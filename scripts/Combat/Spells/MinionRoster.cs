using ArpgBase.Skills;

namespace ArpgBase.Combat.Spells;

public sealed class MinionRoster
{
    private readonly List<Minion> _minions = [];
    private readonly HashSet<MinionKey> _fallenKeys = [];

    public event Action<MinionKey>? MinionSlain;

    public SkillDefinition? Skill { get; private set; }
    public SkillProfile? Profile { get; private set; }
    public int Generation { get; private set; }
    public IEnumerable<Minion> Standing => _minions.Where(minion => minion.IsStanding);

    public void Add(Minion minion)
    {
        _minions.Add(minion);
    }

    public void Remove(Minion minion)
    {
        _minions.Remove(minion);
    }

    public int CountStanding(string definitionId)
    {
        return _minions.Count(minion => minion.IsStanding && minion.Key.DefinitionId == definitionId);
    }

    public void BeginSummoning(SkillDefinition skill, SkillProfile profile)
    {
        Generation++;
        Skill = skill;
        Profile = profile;
        _fallenKeys.Clear();
        foreach (var minion in _minions)
        {
            minion.Dismiss();
        }
    }

    public void AdoptGeneration(SkillDefinition skill, SkillProfile profile, int generation)
    {
        Skill = skill;
        Profile ??= profile;
        if (Generation == generation)
        {
            return;
        }

        Generation = generation;
        _fallenKeys.Clear();
    }

    public void AdoptProfile(SkillProfile? profile)
    {
        Profile = profile;
    }

    public bool HasFallen(MinionKey key) => _fallenKeys.Contains(key);

    public void MarkFallen(MinionKey key)
    {
        _fallenKeys.Add(key);
    }

    public void ReportSlain(MinionKey key)
    {
        MinionSlain?.Invoke(key);
    }

    public void Slay(MinionKey key, int generation)
    {
        if (generation != Generation)
        {
            return;
        }

        foreach (var minion in _minions.Where(minion => minion.Key == key))
        {
            minion.Dismiss();
        }
    }

    public void Regroup()
    {
        foreach (var minion in _minions)
        {
            minion.Regroup();
        }
    }
}
