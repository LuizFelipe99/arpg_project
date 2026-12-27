using System.Text.Json;
using ArpgBase.Items;

namespace Arpg.Api.Market;

public sealed record MarketQuery(
    string? Text,
    EquipmentSlot? Slot,
    string? RarityId,
    MarketOrder? Order,
    int? Page,
    string? ClassId,
    string? CurrencyId,
    int? MinimumLevel,
    int? MaximumLevel,
    long? MinimumPrice,
    long? MaximumPrice,
    int? MinimumSockets,
    string[]? Base,
    string[]? Affix,
    string[]? Budget);

public sealed record MarketOffer(
    Guid Id,
    JsonElement Item,
    long Price,
    string? CurrencyId,
    string SellerName,
    DateTimeOffset ExpiresAt,
    bool IsOwn);

public sealed record MarketPage(IReadOnlyList<MarketOffer> Offers, bool HasNextPage);

public sealed record OwnListing(
    Guid Id, JsonElement Item, long Price, string? CurrencyId, DateTimeOffset ExpiresAt, bool IsSold);

public sealed record OwnMarket(IReadOnlyList<OwnListing> Listings);
