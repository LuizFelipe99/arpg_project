namespace Arpg.Api.Saves;

public sealed class AccountSave
{
    public Guid AccountId { get; init; }
    public long Revision { get; set; }
    public Guid? LastBatchId { get; set; }
    public string? Stash { get; set; }
    public string? Currencies { get; set; }
    public string? Wallet { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
