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
    int Page = 0)
{
    public string? ClassId { get; init; }
    public string? CurrencyId { get; init; }
    public long? MinimumLevel { get; init; }
    public long? MaximumLevel { get; init; }
    public long? MinimumPrice { get; init; }
    public long? MaximumPrice { get; init; }
    public int MinimumSockets { get; init; }
    public IReadOnlyList<string> BaseIds { get; init; } = [];
    public IReadOnlyList<AffixRequirement> Affixes { get; init; } = [];
    public IReadOnlyDictionary<string, long>? Budget { get; init; }

    public string ToQuery()
    {
        IEnumerable<(string Name, string? Value)> parameters =
        [
            ("order", Order.ToString()),
            ("page", Page.ToString()),
            ("slot", Slot?.ToString()),
            ("rarityId", RarityId),
            ("text", Text),
            ("classId", ClassId),
            ("currencyId", CurrencyId),
            ("minimumLevel", MinimumLevel?.ToString()),
            ("maximumLevel", MaximumLevel?.ToString()),
            ("minimumPrice", MinimumPrice?.ToString()),
            ("maximumPrice", MaximumPrice?.ToString()),
            ("minimumSockets", MinimumSockets > 0 ? MinimumSockets.ToString() : null),
            .. BaseIds.Select(baseId => ("base", (string?)baseId)),
            .. Affixes.Select(affix => ("affix", (string?)affix.ToQuery())),
            .. (Budget ?? new Dictionary<string, long>()).Select(entry => ("budget", (string?)$"{entry.Key}:{entry.Value}"))
        ];
        return string.Join('&', parameters
            .Where(parameter => !string.IsNullOrEmpty(parameter.Value))
            .Select(parameter => $"{parameter.Name}={Uri.EscapeDataString(parameter.Value!)}"));
    }
}

public sealed record MarketOffer(
    Guid Id, ItemInstance Item, long Price, string SellerName, DateTimeOffset ExpiresAt, bool IsOwn, string? CurrencyId = null);

public sealed record MarketPage(IReadOnlyList<MarketOffer> Offers, bool HasNextPage);

public sealed record OwnListing(Guid Id, ItemInstance Item, long Price, DateTimeOffset ExpiresAt, bool IsSold, string? CurrencyId = null);

public sealed record OwnMarket(IReadOnlyList<OwnListing> Listings);

public sealed class OnlineMarket(AccountApi api, GameCatalog catalog)
{
    public async Task<ApiResult<MarketPage>> SearchAsync(
        MarketSearch search, CancellationToken cancellationToken = default)
    {
        var result = await api.SearchMarketAsync(search.ToQuery(), cancellationToken);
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
                    offer.Id, item, offer.Price, offer.SellerName, offer.ExpiresAt, offer.IsOwn, offer.CurrencyId));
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
                listings.Add(new OwnListing(
                    listing.Id, item, listing.Price, listing.ExpiresAt, listing.IsSold, listing.CurrencyId));
            }
        }

        return ApiResult<OwnMarket>.Succeed(new OwnMarket(listings));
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
