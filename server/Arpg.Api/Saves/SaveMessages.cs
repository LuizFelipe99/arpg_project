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
    IReadOnlyList<CharacterDocument>? Characters,
    IReadOnlyList<Guid>? ArchivedCharacterIds,
    JsonElement? Stash,
    JsonElement? Currencies,
    JsonElement? Wallet);

public sealed record ActionRequest(
    Guid RequestId, long Revision, SaveBatch? Changes, Guid? CharacterId, JsonElement? Action);

public sealed record ActionReply(
    long Revision, JsonElement? Outcome, JsonElement? Change, CharacterDocument? CreatedCharacter);
