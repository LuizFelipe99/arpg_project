using System.Text.Json;

namespace ArpgBase.Accounts;

public sealed record Credentials(string Name, string Password);

public sealed record AccountProfile(Guid Id, string Name);

public sealed record SignedInAccount(AccountProfile Account, string Token);

public sealed record CharacterDocument(Guid Id, JsonElement Content);

public sealed record AccountSnapshot(
    long Revision,
    IReadOnlyList<CharacterDocument> Characters,
    JsonElement? Stash,
    JsonElement? Currencies,
    JsonElement? Wallet);

public sealed record SaveBatch(
    IReadOnlyList<CharacterDocument> Characters,
    IReadOnlyList<Guid> ArchivedCharacterIds,
    JsonElement? Stash,
    JsonElement? Currencies,
    JsonElement? Wallet);

public sealed record ActionRequest(
    Guid RequestId, long Revision, SaveBatch? Changes, Guid? CharacterId, JsonElement? Action);

public sealed record ActionReply(
    long Revision, JsonElement? Outcome, JsonElement? Change, CharacterDocument? CreatedCharacter);

public sealed record OfferDocument(
    Guid Id, JsonElement Item, long Price, string SellerName, DateTimeOffset ExpiresAt, bool IsOwn, string? CurrencyId = null);

public sealed record MarketPageDocument(IReadOnlyList<OfferDocument> Offers, bool HasNextPage);

public sealed record OwnListingDocument(
    Guid Id, JsonElement Item, long Price, DateTimeOffset ExpiresAt, bool IsSold, string? CurrencyId = null);

public sealed record OwnMarketDocument(IReadOnlyList<OwnListingDocument> Listings);

public sealed record ChatDraft(string Text, Guid? CharacterId = null, Guid? ItemId = null, bool IsTrade = false);

public sealed record ChatMessageDocument(
    long Id, string Sender, string Text, JsonElement? Item = null, bool IsDrop = false, bool IsTrade = false);

public sealed record ChatPageDocument(IReadOnlyList<ChatMessageDocument> Messages, long LastMessageId);
