using System.Text.Json;
using ArpgBase.Items;

namespace Arpg.Api.Market;

public sealed record MarketQuery(string? Text, EquipmentSlot? Slot, string? RarityId, MarketOrder? Order, int? Page);

public sealed record MarketOffer(
    Guid Id, JsonElement Item, long Price, string SellerName, DateTimeOffset ExpiresAt, bool IsOwn);

public sealed record MarketPage(IReadOnlyList<MarketOffer> Offers, bool HasNextPage);

public sealed record OwnListing(Guid Id, JsonElement Item, long Price, DateTimeOffset ExpiresAt, bool IsSold);

public sealed record OwnMarket(IReadOnlyList<OwnListing> Listings);
