using ArpgBase.Items;

namespace ArpgBase.Authority;

public sealed record MarketListing(
    Guid Id, Guid AccountId, string SellerName, ItemInstance Item, long Price, DateTimeOffset ExpiresAt)
{
    public bool IsSold { get; init; }
}

public interface IMarketBoard
{
    Task<int> CountUnsoldAsync(Guid accountId);

    Task AddAsync(MarketListing listing);

    Task<MarketListing?> LockAsync(Guid listingId);

    Task MarkSoldAsync(Guid listingId);

    Task RemoveAsync(Guid listingId);

    Task<long> TakeSalesAsync(Guid accountId);
}
