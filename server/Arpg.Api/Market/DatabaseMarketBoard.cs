using Arpg.Api.Persistence;
using Arpg.Api.Saves;
using ArpgBase.Authority;
using ArpgBase.Core;
using ArpgBase.Items;
using Microsoft.EntityFrameworkCore;

namespace Arpg.Api.Market;

public sealed class DatabaseMarketBoard(
    ArpgDatabase database, GameCatalog catalog, ItemSearch itemSearch, TimeProvider clock) : IMarketBoard
{
    public Task<int> CountUnsoldAsync(Guid accountId)
    {
        return database.MarketListings.CountAsync(listing => listing.AccountId == accountId && listing.SoldAt == null);
    }

    public Task AddAsync(MarketListing listing)
    {
        database.MarketListings.Add(new StoredListing
        {
            Id = listing.Id,
            AccountId = listing.AccountId,
            ItemId = listing.Item.Id,
            SellerName = listing.SellerName,
            Content = SaveDocuments.Write(listing.Item),
            Slot = catalog.GetItem(listing.Item.DefinitionId).Slot,
            RarityId = listing.Item.RarityId,
            ItemLevel = listing.Item.ItemLevel,
            SearchText = SearchText.Normalize(itemSearch.Describe(listing.Item)),
            Price = listing.Price,
            CurrencyId = listing.CurrencyId,
            CreatedAt = clock.GetUtcNow(),
            ExpiresAt = listing.ExpiresAt
        });
        return Task.CompletedTask;
    }

    public async Task<MarketListing?> LockAsync(Guid listingId)
    {
        var listing = await database.MarketListings
            .FromSql($"SELECT * FROM market_listings WHERE id = {listingId} FOR UPDATE")
            .SingleOrDefaultAsync();
        return listing is null ? null : Read(listing);
    }

    public async Task MarkSoldAsync(Guid listingId)
    {
        var listing = await database.MarketListings.SingleAsync(entry => entry.Id == listingId);
        listing.SoldAt = clock.GetUtcNow();
    }

    public async Task RemoveAsync(Guid listingId)
    {
        database.MarketListings.Remove(await database.MarketListings.SingleAsync(entry => entry.Id == listingId));
    }

    public async Task<IReadOnlyList<MarketListing>> LockSalesAsync(Guid accountId)
    {
        var sales = await database.MarketListings
            .FromSql($"SELECT * FROM market_listings WHERE account_id = {accountId} AND sold_at IS NOT NULL ORDER BY id FOR UPDATE")
            .ToListAsync();
        return sales.Select(Read).ToList();
    }

    private static MarketListing Read(StoredListing listing)
    {
        return new MarketListing(
            listing.Id,
            listing.AccountId,
            listing.SellerName,
            SaveDocuments.Read<ItemInstance>(listing.Content),
            listing.Price,
            listing.ExpiresAt)
        {
            CurrencyId = listing.CurrencyId,
            IsSold = listing.SoldAt is not null
        };
    }
}
