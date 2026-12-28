namespace ArpgBase.Combat.Spells;

public sealed class MinionRoster
{
    private readonly List<Minion> _minions = [];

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
        return _minions.Count(minion => minion.IsStanding && minion.DefinitionId == definitionId);
    }

    public void DismissAll()
    {
        foreach (var minion in _minions)
        {
            minion.Dismiss();
        }
    }
}
