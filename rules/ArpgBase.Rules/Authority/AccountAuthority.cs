using ArpgBase.Actions;
using ArpgBase.Contracts;
using ArpgBase.Core;
using ArpgBase.Inspection;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;

namespace ArpgBase.Authority;

public sealed class AccountAuthority(GameCatalog catalog, SaveLimits limits)
{
    public const int MaximumCharacterCount = 12;
    public const int MaximumNameLength = 16;

    private static readonly TimeSpan CreationWindow = TimeSpan.FromDays(1);

    private readonly LootClerk _lootClerk = new(catalog, limits);
    private readonly TradeClerk _tradeClerk = new();
    private readonly MarketClerk _marketClerk = new(catalog);
    private readonly ContractWitness _contractWitness = new(catalog, limits);
    private readonly ProgressClerk _progressClerk = new(catalog);

    public async Task<ActionResult> RunAsync(
        AccountState state,
        Guid? characterId,
        GameAction action,
        IItemExchange exchange,
        IMarketBoard market,
        DateTimeOffset now)
    {
        if (action is CreateCharacter creation)
        {
            return Create(state, creation, now);
        }

        if (characterId is not { } knownId || !state.Characters.TryGetValue(knownId, out var save))
        {
            return Refuse(state, "Personagem não encontrado.");
        }

        return action switch
        {
            DropItem or PickUpItem or OfferTrade or CheckTrade or CancelTrade =>
                await ExchangeAsync(state, knownId, action, exchange),
            MarketAction marketAction => await _marketClerk.RunAsync(state, knownId, marketAction, market, now),
            CompleteContract completion => RewardContract(state, knownId, save, completion, now),
            CollectLoot loot => Collect(state, knownId, save, loot, now),
            RestockMerchant restock => Restock(state, knownId, save, restock, now),
            _ => Execute(state, knownId, save, action)
        };
    }

    public async Task<AccountState> OpenAsync(AccountState state, IItemExchange exchange)
    {
        var openedState = state with
        {
            Ledger = state.Ledger with
            {
                LooseItems = [],
                LooseCurrencies = [],
                LooseGold = 0L,
                MerchantCustomerId = null,
                Merchant = new MerchantSave()
            }
        };
        foreach (var trade in await exchange.ListTradesAsync(state.AccountId))
        {
            if (FindReceiver(openedState, trade.CharacterId) is not { } receiverId)
            {
                continue;
            }

            openedState = GiveItems(openedState, receiverId, trade.ReceivedItems ?? trade.OfferedItems);
            await exchange.RemoveTradeAsync(trade.Id);
        }

        return openedState;
    }

    private static Guid? FindReceiver(AccountState state, Guid characterId)
    {
        return state.Characters.ContainsKey(characterId)
            ? characterId
            : state.Characters.Keys.Cast<Guid?>().FirstOrDefault();
    }

    private static AccountState GiveItems(AccountState state, Guid characterId, IEnumerable<ItemInstance> items)
    {
        var save = state.Characters[characterId];
        return state.WithCharacter(characterId, save with { Inventory = [.. save.Inventory, .. items] });
    }

    private static ActionResult Refuse(AccountState state, string reason) => new(state, ActionOutcome.Fail(reason));

    private ActionResult Create(AccountState state, CreateCharacter creation, DateTimeOffset now)
    {
        var name = creation.Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > MaximumNameLength || name.Any(char.IsControl))
        {
            return Refuse(state, $"O nome precisa ter de 1 a {MaximumNameLength} letras.");
        }

        if (state.Characters.Count >= MaximumCharacterCount)
        {
            return Refuse(state, $"A conta pode ter até {MaximumCharacterCount} personagens.");
        }

        if (catalog.Classes.FirstOrDefault(candidate => candidate.Id == creation.ClassId) is not { } characterClass)
        {
            return Refuse(state, "Classe desconhecida.");
        }

        var recentCreations = state.Ledger.CharacterCreations
            .Where(createdAt => now - createdAt < CreationWindow)
            .ToList();
        if (recentCreations.Count >= limits.MaximumCharactersCreatedPerDay)
        {
            return Refuse(state, "Personagens demais criados hoje. Tente de novo amanhã.");
        }

        var save = new CharacterFactory(catalog, Random.Shared).Create(name, characterClass);
        return new ActionResult(
            state.WithCharacter(save.Id, save) with
            {
                Ledger = state.Ledger with { CharacterCreations = [.. recentCreations, now] }
            },
            ActionOutcome.Complete() with { CreatedCharacterId = save.Id });
    }

    private ActionResult RewardContract(
        AccountState state, Guid characterId, CharacterSave save, CompleteContract completion, DateTimeOffset now)
    {
        var weekKey = ContractWeek.FindKey(now.UtcDateTime);
        var weekPrefix = ContractWitness.CreateWeekPrefix(weekKey);
        var rewardKey = ContractWitness.CreateKey(weekKey, characterId, completion.ContractId);
        if (state.Ledger.RewardedContracts.Contains(rewardKey))
        {
            return Refuse(state, "Este contrato já foi pago.");
        }

        var paymentCount = state.Ledger.RewardedContracts.Count(key =>
            key.StartsWith(weekPrefix, StringComparison.Ordinal)
            && key.EndsWith($":{completion.ContractId}", StringComparison.Ordinal));
        if (paymentCount >= limits.MaximumContractPaymentsPerWeek)
        {
            return Refuse(state, "A conta já recebeu este contrato vezes demais nesta semana.");
        }

        if (!_contractWitness.HasProof(state.Ledger, characterId, completion.ContractId, now))
        {
            return Refuse(state, "O servidor ainda não viu este contrato ser cumprido.");
        }

        var result = Execute(state, characterId, save, completion);
        if (!result.Outcome.IsCompleted)
        {
            return result;
        }

        var rewardedContracts = state.Ledger.RewardedContracts
            .Where(key => key.StartsWith(weekPrefix, StringComparison.Ordinal))
            .Append(rewardKey)
            .ToList();
        return result with
        {
            State = result.State with { Ledger = result.State.Ledger with { RewardedContracts = rewardedContracts } }
        };
    }

    private ActionResult Collect(
        AccountState state, Guid characterId, CharacterSave save, CollectLoot loot, DateTimeOffset now)
    {
        if (_lootClerk.Correct(loot) is not { } correctedLoot)
        {
            return Refuse(state, "Origem de loot desconhecida.");
        }

        if (!_lootClerk.IsWithinPace(state.Ledger, correctedLoot, now))
        {
            return Refuse(state, "Recompensas demais em pouco tempo.") with { PaceWarning = "loot recusado por excesso" };
        }

        var result = Execute(state, characterId, save, correctedLoot);
        var (ledger, warning) = _lootClerk.Register(result.State.Ledger, correctedLoot, result.Outcome, now);
        var recordedState = result.State.WithCharacter(
            characterId, _progressClerk.Record(result.State.Characters[characterId], correctedLoot));
        return result with
        {
            State = recordedState with { Ledger = _contractWitness.Record(ledger, characterId, correctedLoot, now) },
            PaceWarning = warning
        };
    }

    private ActionResult Restock(
        AccountState state, Guid characterId, CharacterSave save, RestockMerchant restock, DateTimeOffset now)
    {
        var restockInterval = TimeSpan.FromSeconds(limits.MerchantRestockSeconds);
        if (state.Ledger.MerchantRestockedAt is { } restockedAt && now - restockedAt < restockInterval)
        {
            return Refuse(state, "A mercadora ainda está arrumando a banca.");
        }

        var result = Execute(state, characterId, save, restock);
        return result with
        {
            State = result.State with { Ledger = result.State.Ledger with { MerchantRestockedAt = now } }
        };
    }

    private ActionResult Execute(AccountState state, Guid characterId, CharacterSave save, GameAction action)
    {
        var saves = new MemorySaveStore(state);
        var character = new Character(save, catalog);
        var wallet = new AccountWallet(saves);
        var stash = new AccountStash(saves, catalog, DoNothing);
        stash.Reload();
        var merchant = new Merchant(
            catalog, new LootGenerator(catalog, Random.Shared), wallet, character, DoNothing, Random.Shared);
        if (state.Ledger.MerchantCustomerId == characterId)
        {
            merchant.Load(state.Ledger.Merchant);
        }

        var savedCharacter = character.ToSave();
        var tabCount = stash.Tabs.Count;
        var executor = new ActionExecutor(catalog, Random.Shared, character, wallet, stash, merchant, DoNothing);
        var outcome = executor.Execute(action);
        if (!outcome.IsCompleted)
        {
            return new ActionResult(state, outcome);
        }

        var changedCharacter = character.ToSave();
        var change = AccountChange.Compare(savedCharacter, changedCharacter) with
        {
            Gold = wallet.Gold - state.Wallet.Gold,
            HunterMarks = wallet.HunterMarks - state.Wallet.HunterMarks,
            StashTabCount = stash.Tabs.Count - tabCount
        };
        var merchantSave = merchant.ToSave();
        var changedState = state.WithCharacter(characterId, changedCharacter) with
        {
            Wallet = new WalletSave(wallet.Gold, wallet.HunterMarks),
            Stash = change.StashTabCount == 0 ? state.Stash : saves.Read<StashSave>(AccountDocument.StashTabs),
            Ledger = state.Ledger with { Merchant = merchantSave, MerchantCustomerId = characterId }
        };
        return new ActionResult(
            changedState, IsMerchantAction(action) ? outcome with { Merchant = merchantSave } : outcome, change);
    }

    private async Task<ActionResult> ExchangeAsync(
        AccountState state, Guid characterId, GameAction action, IItemExchange exchange)
    {
        var save = new Character(state.Characters[characterId], catalog).ToSave();
        var result = action switch
        {
            DropItem drop => await _tradeClerk.DropAsync(save, drop, exchange),
            PickUpItem pickUp => await _tradeClerk.PickUpAsync(save, pickUp, exchange),
            OfferTrade offer => await _tradeClerk.OfferAsync(save, new TradeParty(state.AccountId, characterId), offer, exchange),
            CheckTrade check => await _tradeClerk.CheckAsync(save, state.AccountId, check.TradeId, false, exchange),
            CancelTrade cancel => await _tradeClerk.CheckAsync(save, state.AccountId, cancel.TradeId, true, exchange),
            _ => new ExchangeResult(save, ActionOutcome.Fail("Ação desconhecida."))
        };
        if (!result.Outcome.IsCompleted)
        {
            return new ActionResult(state, result.Outcome);
        }

        return new ActionResult(
            state.WithCharacter(characterId, result.Save), result.Outcome, AccountChange.Compare(save, result.Save));
    }

    private static bool IsMerchantAction(GameAction action)
    {
        return action is RestockMerchant or EndMerchantVisit or SellItems or BuyItem;
    }

    private static void DoNothing()
    {
    }
}
