using System.Text.Json;
using Arpg.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Arpg.Api.Saves;

public sealed class SaveService(ArpgDatabase database, SaveInspector inspector, TimeProvider clock)
{
    public async Task<AccountSnapshot> LoadAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var save = await LockAsync(accountId, cancellationToken);
        var characters = await database.Characters
            .AsNoTracking()
            .Where(character => character.AccountId == accountId && character.ArchivedAt == null)
            .OrderBy(character => character.CreatedAt)
            .ToListAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new AccountSnapshot(
            save.Revision,
            characters.Select(character => new CharacterDocument(character.Id, Parse(character.Content))).ToList(),
            ParseOptional(save.Stash),
            ParseOptional(save.Currencies),
            ParseOptional(save.Wallet));
    }

    public async Task<SaveResult> StoreAsync(Guid accountId, SaveBatch batch, CancellationToken cancellationToken)
    {
        var characters = batch.Characters ?? [];
        var archivedIds = (batch.ArchivedCharacterIds ?? []).ToHashSet();
        var summaries = characters.Select(character => CharacterDocumentReader.Read(character.Content)).ToList();
        if (summaries.Contains(null) || !HasUniqueIds(characters) || !HasStorableDocuments(batch))
        {
            return SaveResult.Fail(SaveError.InvalidSave);
        }

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var save = await LockAsync(accountId, cancellationToken);
        if (save.LastBatchId == batch.BatchId)
        {
            return SaveResult.Succeed(save.Revision);
        }

        if (save.Revision != batch.Revision)
        {
            return SaveResult.Fail(SaveError.SaveConflict);
        }

        var storedCharacters = await database.Characters
            .Where(character => character.AccountId == accountId)
            .ToDictionaryAsync(character => character.Id, cancellationToken);
        if (storedCharacters.Values.Any(character =>
            character.ArchivedAt is not null && characters.Any(document => document.Id == character.Id)))
        {
            return SaveResult.Fail(SaveError.InvalidSave);
        }

        var activeCharacters = storedCharacters.Values.Where(character => character.ArchivedAt is null).ToList();
        if (inspector.FindError(save, activeCharacters, batch) is { } error)
        {
            return SaveResult.Fail(error);
        }

        foreach (var (document, summary) in characters.Zip(summaries))
        {
            StoreCharacter(accountId, document, summary!, storedCharacters);
        }

        ArchiveCharacters(archivedIds, storedCharacters);
        if (storedCharacters.Values.Count(character => character.ArchivedAt is null)
            > CharacterDocumentReader.MaximumCharacterCount)
        {
            return SaveResult.Fail(SaveError.TooManyCharacters);
        }

        save.Stash = batch.Stash?.GetRawText() ?? save.Stash;
        save.Currencies = batch.Currencies?.GetRawText() ?? save.Currencies;
        save.Wallet = batch.Wallet?.GetRawText() ?? save.Wallet;
        save.Revision++;
        save.LastBatchId = batch.BatchId;
        save.UpdatedAt = clock.GetUtcNow();
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return SaveResult.Succeed(save.Revision);
    }

    private async Task<AccountSave> LockAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await database.Database.ExecuteSqlAsync(
            $"INSERT INTO account_saves (account_id, revision, updated_at) VALUES ({accountId}, 0, {clock.GetUtcNow()}) ON CONFLICT DO NOTHING",
            cancellationToken);
        return await database.AccountSaves
            .FromSql($"SELECT * FROM account_saves WHERE account_id = {accountId} FOR UPDATE")
            .SingleAsync(cancellationToken);
    }

    private void StoreCharacter(
        Guid accountId,
        CharacterDocument document,
        CharacterSummary summary,
        Dictionary<Guid, SavedCharacter> storedCharacters)
    {
        var now = clock.GetUtcNow();
        if (!storedCharacters.TryGetValue(document.Id, out var character))
        {
            character = new SavedCharacter
            {
                AccountId = accountId,
                Id = document.Id,
                Name = summary.Name,
                ClassId = summary.ClassId,
                Level = summary.Level,
                Content = document.Content.GetRawText(),
                CreatedAt = now,
                UpdatedAt = now
            };
            storedCharacters[document.Id] = character;
            database.Characters.Add(character);
            return;
        }

        character.Name = summary.Name;
        character.ClassId = summary.ClassId;
        character.Level = summary.Level;
        character.Content = document.Content.GetRawText();
        character.UpdatedAt = now;
    }

    private void ArchiveCharacters(HashSet<Guid> archivedIds, Dictionary<Guid, SavedCharacter> storedCharacters)
    {
        foreach (var archivedId in archivedIds)
        {
            if (storedCharacters.TryGetValue(archivedId, out var character))
            {
                character.ArchivedAt ??= clock.GetUtcNow();
            }
        }
    }

    private static bool HasUniqueIds(IReadOnlyList<CharacterDocument> characters)
    {
        return characters.DistinctBy(character => character.Id).Count() == characters.Count;
    }

    private static bool HasStorableDocuments(SaveBatch batch)
    {
        return new[] { batch.Stash, batch.Currencies, batch.Wallet }
            .All(document => document is not { } content || CharacterDocumentReader.IsStorable(content));
    }

    private static JsonElement Parse(string content) => JsonSerializer.Deserialize<JsonElement>(content);

    private static JsonElement? ParseOptional(string? content) => content is null ? null : Parse(content);
}
