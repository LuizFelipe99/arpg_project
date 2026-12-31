using ArpgBase.Core;
using ArpgBase.Inspection;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;

namespace ArpgBase.Authority;

public sealed record SaveReview(AccountState? State, string? Problem);

public sealed class SaveGate(GameCatalog catalog, SaveLimits limits)
{
    private readonly CharacterInspector _characterInspector = new(catalog);
    private readonly ProgressInspector _progressInspector = new(catalog);
    private readonly LegacyItemUpgrader _itemUpgrader = new(catalog);

    public SaveReview Review(AccountState accepted, ReceivedChanges changes)
    {
        if (!changes.IsComplete)
        {
            return Refuse("save incompleto");
        }

        if (changes.Characters.Keys.FirstOrDefault(id => !accepted.Characters.ContainsKey(id)) is var unknownId
            && unknownId != Guid.Empty)
        {
            return Refuse($"personagem desconhecido {unknownId}");
        }

        var received = Merge(accepted, changes);
        var problem = FindCharacterProblem(accepted, received, changes)
            ?? FindStashProblem(accepted.Stash, changes.Stash)
            ?? FindItemProblem(accepted, received)
            ?? FindCurrencyProblem(accepted, received)
            ?? FindWalletProblem(accepted, received);
        return problem is null ? new SaveReview(Settle(accepted, received), null) : Refuse(problem);
    }

    private static SaveReview Refuse(string problem) => new(null, problem);

    private static AccountState Merge(AccountState accepted, ReceivedChanges changes)
    {
        var characters = new Dictionary<Guid, CharacterSave>(accepted.Characters);
        foreach (var (characterId, save) in changes.Characters)
        {
            characters[characterId] = KeepServerFields(accepted.Characters[characterId], save);
        }

        foreach (var archivedId in changes.ArchivedCharacterIds)
        {
            characters.Remove(archivedId);
        }

        return accepted with
        {
            Characters = characters,
            Stash = changes.Stash ?? accepted.Stash,
            Currencies = changes.Currencies is { } currencies
                ? currencies with { PendingTransfers = [] }
                : accepted.Currencies,
            Wallet = changes.Wallet ?? accepted.Wallet
        };
    }

    private static CharacterSave KeepServerFields(CharacterSave accepted, CharacterSave received)
    {
        return received with
        {
            Id = accepted.Id,
            Name = accepted.Name,
            ClassId = accepted.ClassId,
            Level = accepted.Level,
            Experience = accepted.Experience,
            ParagonLevel = accepted.ParagonLevel,
            ParagonExperience = accepted.ParagonExperience,
            ClaimedQuestIds = accepted.ClaimedQuestIds,
            QuestProgress = accepted.QuestProgress,
            HighestRiftLevel = accepted.HighestRiftLevel,
            DefeatedRiftBossIds = accepted.DefeatedRiftBossIds,
            TormentVictoryIds = accepted.TormentVictoryIds
        };
    }

    private string? FindCharacterProblem(AccountState accepted, AccountState received, ReceivedChanges changes)
    {
        foreach (var characterId in changes.Characters.Keys.Where(received.Characters.ContainsKey))
        {
            var save = received.Characters[characterId];
            var problem = _characterInspector.FindProblem(save)
                ?? _progressInspector.FindProblem(save)
                ?? FindPotionProblem(accepted.Characters[characterId], save)
                ?? FindInventoryProblem(accepted.Characters[characterId], save);
            if (problem is not null)
            {
                return $"{save.Name}: {problem}";
            }
        }

        return null;
    }

    private string? FindPotionProblem(CharacterSave accepted, CharacterSave received)
    {
        var ownedIds = new Character(accepted, catalog).PotionBelt.OwnedEffectIds;
        var unknownId = received.OwnedEffectPotionIds.FirstOrDefault(potionId => !ownedIds.Contains(potionId));
        return unknownId is null ? null : $"poção {unknownId} sem compra";
    }

    private static string? FindInventoryProblem(CharacterSave accepted, CharacterSave received)
    {
        return received.Inventory.Count > Math.Max(Character.InventoryCapacity, accepted.Inventory.Count)
            ? "mochila maior do que o permitido"
            : null;
    }

    private string? FindStashProblem(StashSave? accepted, StashSave? received)
    {
        if (received is null)
        {
            return null;
        }

        var ownedTabCount = Math.Max(catalog.Stash.StartingTabCount, accepted?.Tabs.Count ?? 0);
        return received.Tabs.Count > ownedTabCount || received.Tabs.Any(tab => tab.Items.Count > catalog.Stash.TabCapacity)
            ? "baú maior do que o comprado"
            : null;
    }

    private string? FindItemProblem(AccountState accepted, AccountState received)
    {
        var knownItems = accepted.ListItems()
            .OfType<ItemInstance>()
            .Concat(accepted.Ledger.LooseItems)
            .Where(catalog.Recognizes)
            .DistinctBy(item => item.Id)
            .ToDictionary(item => item.Id);
        var usedIds = new HashSet<Guid>();
        foreach (var item in received.ListItems())
        {
            if (item is null || !knownItems.TryGetValue(item.Id, out var knownItem))
            {
                return $"item sem origem {item?.DefinitionId}";
            }

            if (!usedIds.Add(item.Id))
            {
                return $"item repetido {item.DefinitionId}";
            }

            if (!IsSame(item, knownItem))
            {
                return $"item alterado {item.DefinitionId}";
            }
        }

        return null;
    }

    private bool IsSame(ItemInstance item, ItemInstance knownItem)
    {
        return ReferenceEquals(item, knownItem)
            || ItemFingerprint.Create(item) == ItemFingerprint.Create(knownItem)
            || ItemFingerprint.Create(item) == ItemFingerprint.Create(_itemUpgrader.Upgrade(knownItem));
    }

    private static string? FindCurrencyProblem(AccountState accepted, AccountState received)
    {
        var hasNegativeCount = received.Characters.Values
            .SelectMany(save => save.Essences.Concat(save.Gems).Concat(save.BossFragments).Concat(save.TormentKeys))
            .Concat(received.Currencies?.Counts ?? [])
            .Any(entry => entry.Value < 0);
        if (hasNegativeCount)
        {
            return "quantidade negativa";
        }

        var acceptedCounts = accepted.CountCurrencies();
        var createdCurrency = received.CountCurrencies().FirstOrDefault(entry => entry.Value
            > acceptedCounts.GetValueOrDefault(entry.Key) + accepted.Ledger.LooseCurrencies.GetValueOrDefault(entry.Key));
        return createdCurrency.Key is null ? null : $"{createdCurrency.Key} sem origem";
    }

    private static string? FindWalletProblem(AccountState accepted, AccountState received)
    {
        var (gold, hunterMarks) = received.Wallet;
        if (gold < 0L || gold > accepted.Wallet.Gold + accepted.Ledger.LooseGold)
        {
            return $"ouro sem origem ({gold})";
        }

        return hunterMarks < 0L || hunterMarks > accepted.Wallet.HunterMarks ? "Marcas sem origem" : null;
    }

    private AccountState Settle(AccountState accepted, AccountState received)
    {
        var keptIds = received.ListItems().OfType<ItemInstance>().Select(item => item.Id).ToHashSet();
        var archivedItemIds = accepted.Characters
            .Where(entry => !received.Characters.ContainsKey(entry.Key))
            .SelectMany(entry => new AccountState(accepted.AccountId, new Dictionary<Guid, CharacterSave> { [entry.Key] = entry.Value }).ListItems())
            .OfType<ItemInstance>()
            .Select(item => item.Id)
            .ToHashSet();
        var looseItems = accepted.Ledger.LooseItems
            .Concat(accepted.ListItems().OfType<ItemInstance>())
            .Where(item => !keptIds.Contains(item.Id) && !archivedItemIds.Contains(item.Id))
            .TakeLast(limits.LooseItemCapacity)
            .ToList();
        var acceptedCounts = accepted.CountCurrencies();
        var receivedCounts = received.CountCurrencies();
        var looseCurrencies = accepted.Ledger.LooseCurrencies
            .Select(entry => (entry.Key, Remaining: entry.Value - (int)Math.Max(
                0L, receivedCounts.GetValueOrDefault(entry.Key) - acceptedCounts.GetValueOrDefault(entry.Key))))
            .Where(entry => entry.Remaining > 0)
            .ToDictionary(entry => entry.Key, entry => entry.Remaining);
        var collectedGold = Math.Max(0L, received.Wallet.Gold - accepted.Wallet.Gold);
        return received with
        {
            Ledger = accepted.Ledger with
            {
                LooseItems = looseItems,
                LooseCurrencies = looseCurrencies,
                LooseGold = accepted.Ledger.LooseGold - collectedGold
            }
        };
    }
}
