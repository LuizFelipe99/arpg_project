namespace ArpgBase.Contracts;

public sealed record ContractSave(int WeekKey, Dictionary<string, int> Progress, List<string> RewardedIds);

public sealed class ContractProgress
{
    private readonly Dictionary<string, int> _progress;
    private readonly HashSet<string> _rewardedIds;

    public ContractProgress(ContractSave? save)
    {
        WeekKey = save?.WeekKey ?? 0;
        _progress = new Dictionary<string, int>(save?.Progress ?? []);
        _rewardedIds = [.. save?.RewardedIds ?? []];
    }

    public event Action? Changed;

    public int WeekKey { get; private set; }

    public void StartWeek(int weekKey)
    {
        if (weekKey == WeekKey)
        {
            return;
        }

        WeekKey = weekKey;
        _progress.Clear();
        _rewardedIds.Clear();
        Changed?.Invoke();
    }

    public int GetProgress(WeeklyContract contract) => Math.Min(_progress.GetValueOrDefault(contract.Id), contract.RequiredProgress);

    public bool IsComplete(WeeklyContract contract) => _rewardedIds.Contains(contract.Id);

    public bool Advance(WeeklyContract contract, int amount)
    {
        if (IsComplete(contract))
        {
            return false;
        }

        _progress[contract.Id] = Math.Min(contract.RequiredProgress, _progress.GetValueOrDefault(contract.Id) + amount);
        var hasCompleted = _progress[contract.Id] >= contract.RequiredProgress && _rewardedIds.Add(contract.Id);
        Changed?.Invoke();
        return hasCompleted;
    }

    public ContractSave ToSave() => new(WeekKey, new Dictionary<string, int>(_progress), [.. _rewardedIds]);
}
