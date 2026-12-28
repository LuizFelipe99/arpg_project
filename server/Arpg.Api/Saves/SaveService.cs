using System.Text.Json;
using Arpg.Api.Chat;
using Arpg.Api.Market;
using Arpg.Api.Persistence;
using ArpgBase.Actions;
using ArpgBase.Authority;
using ArpgBase.Items;
using ArpgBase.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Arpg.Api.Saves;

public sealed class SaveService(
    ArpgDatabase database,
    SaveGate gate,
    AccountAuthority authority,
    DatabaseItemExchange exchange,
    DatabaseMarketBoard market,
    DropHerald herald,
    ChatHub chat,
    TimeProvider clock,
    ILogger<SaveService> logger)
{
    public async Task<AccountSnapshot> LoadAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var save = await LockAsync(accountId, cancellationToken);
        var characters = await FindCharactersAsync(accountId, cancellationToken);
        var storedState = CreateState(save, characters);
        var state = await authority.OpenAsync(storedState, exchange);
        StoreChanges(save, characters, storedState, state);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new AccountSnapshot(
            save.Revision,
            characters.Select(character => new CharacterDocument(character.Id, SaveDocuments.Parse(character.Content))).ToList(),
            SaveDocuments.ParseOptional(save.Stash),
            SaveDocuments.ParseOptional(save.Currencies),
            SaveDocuments.ParseOptional(save.Wallet));
    }

    public async Task<SaveResult> RunAsync(Guid accountId, ActionRequest request, CancellationToken cancellationToken)
    {
        if (!TryReceive(request, out var changes, out var action))
        {
            return SaveResult.Fail(SaveError.InvalidSave);
        }

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var save = await LockAsync(accountId, cancellationToken);
        if (save.LastRequestId == request.RequestId && save.LastReply is { } lastReply)
        {
            return SaveResult.Succeed(SaveDocuments.Read<ActionReply>(lastReply));
        }

        if (save.Revision != request.Revision)
        {
            return SaveResult.Fail(SaveError.SaveConflict);
        }

        var characters = await FindCharactersAsync(accountId, cancellationToken);
        var storedState = CreateState(save, characters);
        var review = gate.Review(storedState, changes);
        if (review.State is not { } state)
        {
            logger.LogWarning("Save recusado na conta {AccountId}: {Problem}", accountId, review.Problem);
            return SaveResult.Fail(SaveError.ImpossibleSave);
        }

        var result = action is null
            ? null
            : await authority.RunAsync(state, request.CharacterId, action, exchange, market, clock.GetUtcNow());
        if (result?.PaceWarning is { } paceWarning)
        {
            logger.LogWarning("Ritmo suspeito na conta {AccountId}: {Pace}", accountId, paceWarning);
        }

        save.Revision++;
        StoreChanges(save, characters, storedState, result?.State ?? state);
        var reply = CreateReply(save.Revision, result);
        save.LastRequestId = request.RequestId;
        save.LastReply = SaveDocuments.Write(reply);
        save.UpdatedAt = clock.GetUtcNow();
        var announcedItems = herald.FindAnnouncedItems(result?.Outcome);
        var finder = announcedItems.Count == 0 ? string.Empty : await DescribeFinderAsync(result!.State, request.CharacterId, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        Announce(finder, announcedItems);
        return SaveResult.Succeed(reply);
    }

    private async Task<string> DescribeFinderAsync(
        AccountState state, Guid? characterId, CancellationToken cancellationToken)
    {
        var accountName = await database.Accounts
            .Where(account => account.Id == state.AccountId)
            .Select(account => account.Name)
            .FirstAsync(cancellationToken);
        var character = state.Characters.GetValueOrDefault(characterId ?? Guid.Empty);
        return DropHerald.DescribeFinder(character?.Name, accountName);
    }

    private void Announce(string finder, IReadOnlyList<ItemInstance> items)
    {
        foreach (var item in items)
        {
            chat.AnnounceDrop(finder, SaveDocuments.ToElement(item));
        }
    }

    private static bool TryReceive(ActionRequest request, out ReceivedChanges changes, out GameAction? action)
    {
        changes = new ReceivedChanges();
        action = null;
        try
        {
            if (request.Changes is { } batch)
            {
                changes = Receive(batch);
            }

            action = request.Action is { } content ? SaveDocuments.Receive<GameAction>(content) : null;
            return true;
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or ArgumentException)
        {
            return false;
        }
    }

    private static ReceivedChanges Receive(SaveBatch batch)
    {
        return new ReceivedChanges
        {
            Characters = (batch.Characters ?? []).ToDictionary(
                character => character.Id, character => SaveDocuments.Receive<CharacterSave>(character.Content)),
            ArchivedCharacterIds = batch.ArchivedCharacterIds ?? [],
            Stash = batch.Stash is { } stash ? SaveDocuments.Receive<StashSave>(stash) : null,
            Currencies = batch.Currencies is { } currencies ? SaveDocuments.Receive<CurrencyStashSave>(currencies) : null,
            Wallet = batch.Wallet is { } wallet ? SaveDocuments.Receive<WalletSave>(wallet) : null
        };
    }

    private static ActionReply CreateReply(long revision, ActionResult? result)
    {
        if (result is null)
        {
            return new ActionReply(revision, null, null, null);
        }

        var createdCharacter = result.Outcome.CreatedCharacterId is { } characterId
            ? new CharacterDocument(characterId, SaveDocuments.ToElement(result.State.Characters[characterId]))
            : null;
        return new ActionReply(
            revision,
            SaveDocuments.ToElement(result.Outcome),
            result.Change is { } change ? SaveDocuments.ToElement(change) : null,
            createdCharacter);
    }

    private static AccountState CreateState(AccountSave save, List<SavedCharacter> characters)
    {
        return new AccountState(
            save.AccountId,
            characters.ToDictionary(
                character => character.Id, character => SaveDocuments.Read<CharacterSave>(character.Content)))
        {
            Stash = SaveDocuments.ReadOptional<StashSave>(save.Stash),
            Currencies = SaveDocuments.ReadOptional<CurrencyStashSave>(save.Currencies),
            Wallet = SaveDocuments.ReadOptional<WalletSave>(save.Wallet) ?? new WalletSave(0L),
            Ledger = SaveDocuments.ReadOptional<AccountLedger>(save.Ledger) ?? new AccountLedger()
        };
    }

    private void StoreChanges(
        AccountSave save, List<SavedCharacter> characters, AccountState storedState, AccountState state)
    {
        StoreCharacters(save.AccountId, characters, storedState, state);
        if (!ReferenceEquals(state.Stash, storedState.Stash))
        {
            save.Stash = state.Stash is null ? null : SaveDocuments.Write(state.Stash);
        }

        if (!ReferenceEquals(state.Currencies, storedState.Currencies))
        {
            save.Currencies = state.Currencies is null ? null : SaveDocuments.Write(state.Currencies);
        }

        if (save.Wallet is null || state.Wallet != storedState.Wallet)
        {
            save.Wallet = SaveDocuments.Write(state.Wallet);
        }

        save.Ledger = SaveDocuments.Write(state.Ledger);
    }

    private void StoreCharacters(
        Guid accountId, List<SavedCharacter> characters, AccountState storedState, AccountState state)
    {
        var now = clock.GetUtcNow();
        foreach (var character in characters)
        {
            if (!state.Characters.TryGetValue(character.Id, out var content))
            {
                character.ArchivedAt = now;
                continue;
            }

            if (ReferenceEquals(content, storedState.Characters[character.Id]))
            {
                continue;
            }

            character.Level = content.Level;
            character.Content = SaveDocuments.Write(content);
            character.UpdatedAt = now;
        }

        var knownIds = characters.Select(character => character.Id).ToHashSet();
        foreach (var (characterId, content) in state.Characters.Where(entry => !knownIds.Contains(entry.Key)))
        {
            database.Characters.Add(new SavedCharacter
            {
                AccountId = accountId,
                Id = characterId,
                Name = content.Name,
                ClassId = content.ClassId,
                Level = content.Level,
                Content = SaveDocuments.Write(content),
                CreatedAt = now,
                UpdatedAt = now
            });
        }
    }

    private Task<List<SavedCharacter>> FindCharactersAsync(Guid accountId, CancellationToken cancellationToken)
    {
        return database.Characters
            .Where(character => character.AccountId == accountId && character.ArchivedAt == null)
            .OrderBy(character => character.CreatedAt)
            .ToListAsync(cancellationToken);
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
}
