namespace Arpg.Api.Saves;

public sealed class AccountSave
{
    public Guid AccountId { get; init; }
    public long Revision { get; set; }
    public Guid? LastRequestId { get; set; }
    public string? Stash { get; set; }
    public string? Currencies { get; set; }
    public string? Wallet { get; set; }
    public string? LastReply { get; set; }
    public string? Ledger { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
