namespace ArpgBase.Players;

public sealed class CurrencyPouch
{
    private readonly Dictionary<string, int> _counts;
    private readonly Func<string, int?> _findStackLimit;

    public CurrencyPouch(IReadOnlyDictionary<string, int> savedCounts, Func<string, int?> findStackLimit)
    {
        _findStackLimit = findStackLimit;
        _counts = savedCounts
            .Where(entry => findStackLimit(entry.Key) is not null && entry.Value > 0)
            .ToDictionary(entry => entry.Key, entry => Math.Min(entry.Value, findStackLimit(entry.Key)!.Value));
    }

    public event Action? Changed;

    public IReadOnlyDictionary<string, int> Counts => _counts;

    public bool Accepts(string currencyId) => _findStackLimit(currencyId) is not null;

    public int Count(string currencyId) => _counts.GetValueOrDefault(currencyId);

    public int CountRoom(string currencyId)
    {
        return _findStackLimit(currencyId) is { } stackLimit ? Math.Max(0, stackLimit - Count(currencyId)) : 0;
    }

    public bool TryAdd(string currencyId, int amount)
    {
        if (amount <= 0 || CountRoom(currencyId) < amount)
        {
            return false;
        }

        _counts[currencyId] = Count(currencyId) + amount;
        Changed?.Invoke();
        return true;
    }

    public void ApplyChange(IReadOnlyDictionary<string, int> changes)
    {
        if (changes.Count == 0)
        {
            return;
        }

        foreach (var (currencyId, amount) in changes)
        {
            _counts[currencyId] = Count(currencyId) + amount;
            if (_counts[currencyId] <= 0)
            {
                _counts.Remove(currencyId);
            }
        }

        Changed?.Invoke();
    }

    public bool TryRemove(string currencyId, int amount)
    {
        if (amount <= 0 || Count(currencyId) < amount)
        {
            return false;
        }

        _counts[currencyId] = Count(currencyId) - amount;
        if (_counts[currencyId] == 0)
        {
            _counts.Remove(currencyId);
        }

        Changed?.Invoke();
        return true;
    }
}
