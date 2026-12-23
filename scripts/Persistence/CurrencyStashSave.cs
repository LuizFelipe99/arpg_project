namespace ArpgBase.Persistence;

public sealed record CurrencyStashSave
{
    public Dictionary<string, int> Counts { get; init; } = [];
    public List<CurrencyTransfer> PendingTransfers { get; init; } = [];
}
