using ArpgBase.Authority;

namespace ArpgBase.Rules.Tests;

public sealed class MemoryMarketBoard : IMarketBoard
{
    private readonly Dictionary<Guid, MarketListing> _listings = [];

    public IReadOnlyCollection<MarketListing> Listings => _listings.Values;

    public Task<int> CountUnsoldAsync(Guid accountId)
    {
        return Task.FromResult(_listings.Values.Count(listing => listing.AccountId == accountId && !listing.IsSold));
    }

    public Task AddAsync(MarketListing listing)
    {
        _listings.Add(listing.Id, listing);
        return Task.CompletedTask;
    }

    public Task<MarketListing?> LockAsync(Guid listingId) => Task.FromResult(_listings.GetValueOrDefault(listingId));

    public Task MarkSoldAsync(Guid listingId)
    {
        _listings[listingId] = _listings[listingId] with { IsSold = true };
        return Task.CompletedTask;
    }

    public Task RemoveAsync(Guid listingId)
    {
        _listings.Remove(listingId);
        return Task.CompletedTask;
    }

    public Task<long> TakeSalesAsync(Guid accountId)
    {
        var sales = _listings.Values.Where(listing => listing.AccountId == accountId && listing.IsSold).ToList();
        sales.ForEach(sale => _listings.Remove(sale.Id));
        return Task.FromResult(sales.Sum(sale => sale.Price));
    }
}
