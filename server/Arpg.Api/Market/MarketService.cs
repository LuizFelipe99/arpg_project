using Arpg.Api.Persistence;
using Arpg.Api.Saves;
using ArpgBase.Core;
using ArpgBase.Items;
using Microsoft.EntityFrameworkCore;

namespace Arpg.Api.Market;

public sealed class MarketService(ArpgDatabase database, GameCatalog catalog, TimeProvider clock)
{
    private const int MaximumPage = 10_000;

    public async Task<MarketPage> SearchAsync(Guid accountId, MarketQuery query, CancellationToken cancellationToken)
    {
        var pageSize = catalog.Market.PageSize;
        var page = Math.Clamp(query.Page ?? 0, 0, MaximumPage);
        var listings = await Sort(Filter(query), query.Order ?? MarketOrder.Newest)
            .ThenBy(listing => listing.Id)
            .Skip(page * pageSize)
            .Take(pageSize + 1)
            .ToListAsync(cancellationToken);
        var offers = listings
            .Take(pageSize)
            .Select(listing => new MarketOffer(
                listing.Id,
                SaveDocuments.Parse(listing.Content),
                listing.Price,
                listing.SellerName,
                listing.ExpiresAt,
                listing.AccountId == accountId))
            .ToList();
        return new MarketPage(offers, listings.Count > pageSize);
    }

    public async Task<OwnMarket> ListOwnAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var listings = await database.MarketListings
            .AsNoTracking()
            .Where(listing => listing.AccountId == accountId)
            .OrderByDescending(listing => listing.CreatedAt)
            .ToListAsync(cancellationToken);
        return new OwnMarket(listings
            .Select(listing => new OwnListing(
                listing.Id,
                SaveDocuments.Parse(listing.Content),
                listing.Price,
                listing.ExpiresAt,
                listing.SoldAt is not null))
            .ToList());
    }

    private IQueryable<StoredListing> Filter(MarketQuery query)
    {
        var now = clock.GetUtcNow();
        var listings = database.MarketListings
            .AsNoTracking()
            .Where(listing => listing.SoldAt == null && listing.ExpiresAt > now);
        if (query.Slot is { } slot)
        {
            listings = listings.Where(listing => listing.Slot == slot);
        }

        if (!string.IsNullOrEmpty(query.RarityId))
        {
            listings = listings.Where(listing => listing.RarityId == query.RarityId);
        }

        foreach (var word in SearchText.FindWords(query.Text ?? string.Empty))
        {
            listings = listings.Where(listing => listing.SearchText.Contains(word));
        }

        return listings;
    }

    private static IOrderedQueryable<StoredListing> Sort(IQueryable<StoredListing> listings, MarketOrder order)
    {
        return order switch
        {
            MarketOrder.Cheapest => listings.OrderBy(listing => listing.Price),
            MarketOrder.MostExpensive => listings.OrderByDescending(listing => listing.Price),
            MarketOrder.HighestLevel => listings.OrderByDescending(listing => listing.ItemLevel),
            _ => listings.OrderByDescending(listing => listing.CreatedAt)
        };
    }
}
