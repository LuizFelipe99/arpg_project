using System.Text.Json;

namespace Arpg.Api.Saves;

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
    IReadOnlyList<CharacterDocument>? Characters,
    IReadOnlyList<Guid>? ArchivedCharacterIds,
    JsonElement? Stash,
    JsonElement? Currencies,
    JsonElement? Wallet);

public sealed record SaveReceipt(long Revision);
