using System.Text.Json;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;

namespace ArpgBase.Accounts;

public sealed record MarketSearch(
    string Text = "",
    EquipmentSlot? Slot = null,
    string? RarityId = null,
    MarketOrder Order = MarketOrder.Newest,
    int Page = 0);

public sealed record MarketOffer(
    Guid Id, ItemInstance Item, long Price, string SellerName, DateTimeOffset ExpiresAt, bool IsOwn);

public sealed record MarketPage(IReadOnlyList<MarketOffer> Offers, bool HasNextPage);

public sealed record OwnListing(Guid Id, ItemInstance Item, long Price, DateTimeOffset ExpiresAt, bool IsSold);

public sealed record OwnMarket(IReadOnlyList<OwnListing> Listings);

public sealed class OnlineMarket(AccountApi api, GameCatalog catalog)
{
    public async Task<ApiResult<MarketPage>> SearchAsync(
        MarketSearch search, CancellationToken cancellationToken = default)
    {
        var result = await api.SearchMarketAsync(DescribeQuery(search), cancellationToken);
        if (result.Content is not { } page)
        {
            return ApiResult<MarketPage>.Fail(result.Failure!);
        }

        var offers = new List<MarketOffer>();
        foreach (var offer in page.Offers)
        {
            if (ReadItem(offer.Item) is { } item)
            {
                offers.Add(new MarketOffer(
                    offer.Id, item, offer.Price, offer.SellerName, offer.ExpiresAt, offer.IsOwn));
            }
        }

        return ApiResult<MarketPage>.Succeed(new MarketPage(offers, page.HasNextPage));
    }

    public async Task<ApiResult<OwnMarket>> ListOwnAsync(CancellationToken cancellationToken = default)
    {
        var result = await api.ListOwnMarketAsync(cancellationToken);
        if (result.Content is not { } market)
        {
            return ApiResult<OwnMarket>.Fail(result.Failure!);
        }

        var listings = new List<OwnListing>();
        foreach (var listing in market.Listings)
        {
            if (ReadItem(listing.Item) is { } item)
            {
                listings.Add(new OwnListing(listing.Id, item, listing.Price, listing.ExpiresAt, listing.IsSold));
            }
        }

        return ApiResult<OwnMarket>.Succeed(new OwnMarket(listings));
    }

    private static string DescribeQuery(MarketSearch search)
    {
        var query = $"order={search.Order}&page={search.Page}";
        if (search.Slot is { } slot)
        {
            query += $"&slot={slot}";
        }

        if (search.RarityId is { } rarityId)
        {
            query += $"&rarityId={Uri.EscapeDataString(rarityId)}";
        }

        return search.Text.Length == 0 ? query : $"{query}&text={Uri.EscapeDataString(search.Text)}";
    }

    private ItemInstance? ReadItem(JsonElement content)
    {
        try
        {
            var item = content.Deserialize<ItemInstance>(SafeJsonFile.SerializerOptions);
            return item is not null && catalog.Recognizes(item) ? item : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
