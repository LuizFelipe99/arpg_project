using ArpgBase.Items;

namespace ArpgBase.Authority;

public sealed record MarketListing(
    Guid Id, Guid AccountId, string SellerName, ItemInstance Item, long Price, DateTimeOffset ExpiresAt)
{
    public string? CurrencyId { get; init; }
    public bool IsSold { get; init; }
}

public interface IMarketBoard
{
    Task<int> CountUnsoldAsync(Guid accountId);

    Task AddAsync(MarketListing listing);

    Task<MarketListing?> LockAsync(Guid listingId);

    Task MarkSoldAsync(Guid listingId);

    Task RemoveAsync(Guid listingId);

    Task<IReadOnlyList<MarketListing>> LockSalesAsync(Guid accountId);
}
