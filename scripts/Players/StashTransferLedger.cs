namespace ArpgBase.Players;

public sealed class StashTransferLedger(IEnumerable<Guid> appliedTransferIds)
{
    private const int RememberedTransferCount = 16;

    private readonly List<Guid> _appliedTransferIds = appliedTransferIds.TakeLast(RememberedTransferCount).ToList();

    public IReadOnlyList<Guid> AppliedTransferIds => _appliedTransferIds;

    public bool HasApplied(Guid transferId) => _appliedTransferIds.Contains(transferId);

    public void Record(Guid transferId)
    {
        _appliedTransferIds.Add(transferId);
        if (_appliedTransferIds.Count <= RememberedTransferCount)
        {
            return;
        }

        _appliedTransferIds.RemoveAt(0);
    }
}
