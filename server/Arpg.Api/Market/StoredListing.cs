using ArpgBase.Items;

namespace Arpg.Api.Market;

public sealed class StoredListing
{
    public required Guid Id { get; init; }
    public required Guid AccountId { get; init; }
    public required Guid ItemId { get; init; }
    public required string SellerName { get; init; }
    public required string Content { get; init; }
    public required EquipmentSlot Slot { get; init; }
    public required string RarityId { get; init; }
    public required int ItemLevel { get; init; }
    public required string SearchText { get; init; }
    public required long Price { get; init; }
    public string? CurrencyId { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset? SoldAt { get; set; }
}
