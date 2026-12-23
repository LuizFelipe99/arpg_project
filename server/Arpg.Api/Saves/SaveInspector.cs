using System.Text.Json;
using ArpgBase.Inspection;
using ArpgBase.Persistence;

namespace Arpg.Api.Saves;

public sealed class SaveInspector(
    AccountInspector inspector, SaveLimits limits, TimeProvider clock, ILogger<SaveInspector> logger)
{
    public SaveError? FindError(
        AccountSave save, IReadOnlyCollection<SavedCharacter> storedCharacters, SaveBatch batch)
    {
        var accepted = new AccountContents(
            storedCharacters.ToDictionary(character => character.Id, character => Parse<CharacterSave>(character.Content)),
            save.Stash is null ? null : Parse<StashSave>(save.Stash));
        if (Receive(accepted, batch) is not { } received)
        {
            return SaveError.InvalidSave;
        }

        if (inspector.FindProblem(accepted, received) is { } problem)
        {
            logger.LogWarning("Save recusado na conta {AccountId}: {Problem}", save.AccountId, problem);
            return SaveError.ImpossibleSave;
        }

        ReportFastProgress(save, storedCharacters, accepted, received, batch);
        return null;
    }

    private static AccountContents? Receive(AccountContents accepted, SaveBatch batch)
    {
        try
        {
            var characters = new Dictionary<Guid, CharacterSave>(accepted.Characters);
            foreach (var document in batch.Characters ?? [])
            {
                characters[document.Id] = Parse<CharacterSave>(document.Content.GetRawText());
            }

            foreach (var archivedId in batch.ArchivedCharacterIds ?? [])
            {
                characters.Remove(archivedId);
            }

            return new AccountContents(
                characters, batch.Stash is { } stash ? Parse<StashSave>(stash.GetRawText()) : accepted.Stash);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private void ReportFastProgress(
        AccountSave save,
        IReadOnlyCollection<SavedCharacter> storedCharacters,
        AccountContents accepted,
        AccountContents received,
        SaveBatch batch)
    {
        foreach (var character in storedCharacters)
        {
            var gainedLevels = (received.Characters.GetValueOrDefault(character.Id)?.Level ?? 0)
                - accepted.Characters[character.Id].Level;
            if (limits.IsLevelGainSuspicious(gainedLevels, clock.GetUtcNow() - character.UpdatedAt))
            {
                logger.LogWarning(
                    "Ritmo suspeito na conta {AccountId}: {Name} ganhou {Levels} níveis",
                    save.AccountId, character.Name, gainedLevels);
            }
        }

        var gainedGold = ReadGold(batch.Wallet) - ReadGold(ParseOptional(save.Wallet));
        if (batch.Wallet is not null && limits.IsGoldGainSuspicious(gainedGold, clock.GetUtcNow() - save.UpdatedAt))
        {
            logger.LogWarning(
                "Ritmo suspeito na conta {AccountId}: ganhou {Gold} de ouro", save.AccountId, gainedGold);
        }
    }

    private static long ReadGold(JsonElement? wallet)
    {
        return wallet is { ValueKind: JsonValueKind.Object } content
            && content.TryGetProperty("gold", out var gold)
            && gold.ValueKind == JsonValueKind.Number
            && gold.TryGetInt64(out var amount)
                ? amount
                : 0L;
    }

    private static JsonElement? ParseOptional(string? content)
    {
        return content is null ? null : JsonSerializer.Deserialize<JsonElement>(content);
    }

    private static TContent Parse<TContent>(string content)
    {
        return JsonSerializer.Deserialize<TContent>(content, SafeJsonFile.SerializerOptions)
            ?? throw new JsonException();
    }
}
