namespace Arpg.Api.Saves;

public sealed class StoredTrade
{
    public required Guid Id { get; init; }
    public required Guid AccountId { get; init; }
    public required string Content { get; set; }
    public required DateTimeOffset CreatedAt { get; init; }
}
