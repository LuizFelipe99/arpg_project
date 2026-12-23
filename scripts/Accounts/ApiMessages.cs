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
    Guid BatchId,
    long Revision,
    IReadOnlyList<CharacterDocument> Characters,
    IReadOnlyList<Guid> ArchivedCharacterIds,
    JsonElement? Stash,
    JsonElement? Currencies,
    JsonElement? Wallet);

public sealed record SaveReceipt(long Revision);
