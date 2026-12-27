using Arpg.Api.Persistence;
using Arpg.Api.Saves;
using ArpgBase.Core;
using ArpgBase.Items;
using Microsoft.EntityFrameworkCore;

namespace Arpg.Api.Market;

public sealed class MarketService(
    ArpgDatabase database, GameCatalog catalog, MarketCatalog marketCatalog, TimeProvider clock)
{
    private const int MaximumPage = 10_000;

    public async Task<MarketPage> SearchAsync(
        Guid accountId, MarketQuery query, MarketFilter filter, CancellationToken cancellationToken)
    {
        var pageSize = catalog.Market.PageSize;
        var page = Math.Clamp(query.Page ?? 0, 0, MaximumPage);
        var listings = await Sort(Filter(query, filter), query.Order ?? MarketOrder.Newest)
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
                listing.CurrencyId,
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
                listing.CurrencyId,
                listing.ExpiresAt,
                listing.SoldAt is not null))
            .ToList());
    }

    private IQueryable<StoredListing> FilterItems(MarketQuery query, MarketFilter filter)
    {
        var definitionIds = marketCatalog.ListDefinitionIds(filter.BaseIds, query.ClassId).ToArray();
        var minimumSockets = query.MinimumSockets ?? 0;
        var hasBudget = filter.Budget is not null;
        return database.MarketListings.FromSql($"""
            SELECT * FROM market_listings
            WHERE content->>'definitionId' = ANY({definitionIds})
                AND content @@ {filter.AffixPath}::jsonpath
                AND COALESCE((content->>'socketCount')::int, 0) >= {minimumSockets}
                AND (NOT {hasBudget}
                    OR price <= COALESCE(
                        ({filter.BudgetDocument}::jsonb->>COALESCE(currency_id, {MarketRules.GoldId}))::bigint, 0))
            """);
    }

    private IQueryable<StoredListing> Filter(MarketQuery query, MarketFilter filter)
    {
        var now = clock.GetUtcNow();
        var listings = FilterItems(query, filter)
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

        if (query.MinimumLevel is { } minimumLevel)
        {
            listings = listings.Where(listing => listing.ItemLevel >= minimumLevel);
        }

        if (query.MaximumLevel is { } maximumLevel)
        {
            listings = listings.Where(listing => listing.ItemLevel <= maximumLevel);
        }

        listings = FilterPrice(listings, query);
        foreach (var word in SearchText.FindWords(query.Text ?? string.Empty))
        {
            listings = listings.Where(listing => listing.SearchText.Contains(word));
        }

        return listings;
    }

    private static IQueryable<StoredListing> FilterPrice(IQueryable<StoredListing> listings, MarketQuery query)
    {
        var hasPriceRange = query.MinimumPrice is not null || query.MaximumPrice is not null;
        if (query.CurrencyId == MarketRules.GoldId || (hasPriceRange && query.CurrencyId is null))
        {
            listings = listings.Where(listing => listing.CurrencyId == null);
        }
        else if (query.CurrencyId is { } currencyId)
        {
            listings = listings.Where(listing => listing.CurrencyId == currencyId);
        }

        if (query.MinimumPrice is { } minimumPrice)
        {
            listings = listings.Where(listing => listing.Price >= minimumPrice);
        }

        return query.MaximumPrice is { } maximumPrice
            ? listings.Where(listing => listing.Price <= maximumPrice)
            : listings;
    }

    private static IOrderedQueryable<StoredListing> Sort(IQueryable<StoredListing> listings, MarketOrder order)
    {
        return order switch
        {
            MarketOrder.Cheapest => listings
                .OrderBy(listing => listing.CurrencyId != null)
                .ThenBy(listing => listing.Price),
            MarketOrder.MostExpensive => listings
                .OrderBy(listing => listing.CurrencyId != null)
                .ThenByDescending(listing => listing.Price),
            MarketOrder.HighestLevel => listings.OrderByDescending(listing => listing.ItemLevel),
            _ => listings.OrderByDescending(listing => listing.CreatedAt)
        };
    }
}
