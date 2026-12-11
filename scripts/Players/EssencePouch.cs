using ArpgBase.Core;
using ArpgBase.Items;

namespace ArpgBase.Players;

public sealed class EssencePouch
{
    private readonly Dictionary<string, int> _counts;
    private readonly GameCatalog _catalog;

    public EssencePouch(IReadOnlyDictionary<string, int> savedCounts, GameCatalog catalog)
    {
        _catalog = catalog;
        _counts = savedCounts
            .Where(entry => catalog.FindEssence(entry.Key) is not null && entry.Value > 0)
            .ToDictionary(entry => entry.Key, entry => Math.Min(entry.Value, catalog.GetEssence(entry.Key).StackLimit));
    }

    public event Action? Changed;

    public IReadOnlyDictionary<string, int> Counts => _counts;

    public int Count(string essenceId) => _counts.GetValueOrDefault(essenceId);

    public int CountRoom(EssenceDefinition essence) => Math.Max(0, essence.StackLimit - Count(essence.Id));

    public bool TryAdd(string essenceId, int amount)
    {
        if (amount <= 0 || _catalog.FindEssence(essenceId) is not { } essence || CountRoom(essence) < amount)
        {
            return false;
        }

        _counts[essenceId] = Count(essenceId) + amount;
        Changed?.Invoke();
        return true;
    }

    public bool TryRemove(string essenceId, int amount)
    {
        if (amount <= 0 || Count(essenceId) < amount)
        {
            return false;
        }

        _counts[essenceId] = Count(essenceId) - amount;
        if (_counts[essenceId] == 0)
        {
            _counts.Remove(essenceId);
        }

        Changed?.Invoke();
        return true;
    }
}
