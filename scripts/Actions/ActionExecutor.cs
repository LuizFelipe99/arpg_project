using ArpgBase.Contracts;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using ArpgBase.Quests;
using ArpgBase.Rifts;

namespace ArpgBase.Actions;

public sealed class ActionExecutor
{
    public const int GemUpgradeRequiredCount = 3;

    private readonly GameCatalog _catalog;
    private readonly LootGenerator _lootGenerator;
    private readonly Character _character;
    private readonly AccountWallet _wallet;
    private readonly AccountStash _stash;
    private readonly Merchant _merchant;
    private readonly Action _saveCharacter;
    private readonly CurrencyApplier _currencyApplier;
    private readonly ItemForge _forge;
    private readonly HunterShop _hunterShop;
    private readonly LootRoller _lootRoller;
    private readonly GemSocketer _socketer;
    private readonly QuestSupplier _questSupplier;

    public ActionExecutor(
        GameCatalog catalog,
        Random random,
        Character character,
        AccountWallet wallet,
        AccountStash stash,
        Merchant merchant,
        Action saveCharacter)
    {
        var lootGenerator = new LootGenerator(catalog, random);
        _catalog = catalog;
        _lootGenerator = lootGenerator;
        _character = character;
        _wallet = wallet;
        _stash = stash;
        _merchant = merchant;
        _saveCharacter = saveCharacter;
        _currencyApplier = new CurrencyApplier(
            character, catalog, new EssenceCrafter(catalog, lootGenerator, character.Class), wallet, saveCharacter);
        _forge = new ItemForge(catalog, lootGenerator, random);
        _hunterShop = new HunterShop(catalog, character, wallet, lootGenerator);
        _lootRoller = new LootRoller(catalog, lootGenerator, random);
        _socketer = new GemSocketer(catalog);
        _questSupplier = new QuestSupplier(catalog, character, lootGenerator);
    }

    public ActionOutcome Execute(GameAction action)
    {
        return action switch
        {
            UseCurrency use => Use(use),
            IdentifyItem identification => Identify(identification),
            ForgeItems forge => Forge(forge),
            UpgradeGem upgrade => Upgrade(upgrade),
            ClaimQuest claim => RewardQuest(claim),
            RestockMerchant => Restock(),
            EndMerchantVisit => EndVisit(),
            SellItems sale => Sell(sale),
            BuyItem purchase => Buy(purchase),
            RemoveGems removal => RemoveItemGems(removal),
            BuyPotion purchase when Enum.IsDefined(purchase.Type) =>
                ActionOutcome.From(_merchant.BuyPotion(_catalog.GetPotion(purchase.Type))),
            BuyEffectPotion purchase => BuyEffect(purchase),
            ExchangeFragments exchange => ActionOutcome.From(_merchant.ExchangeFragments(exchange.BossEnemyId)),
            BuyHunterOffer purchase => BuyFromHunter(purchase),
            BuyStashTab => BuyTab(),
            CompleteContract completion => RewardContract(completion),
            CollectLoot loot => Collect(loot),
            _ => ActionOutcome.Fail(Localize("Ação desconhecida."))
        };
    }

    private ActionOutcome Use(UseCurrency use)
    {
        if (FindCarried(use.ItemId) is not { } item)
        {
            return ActionOutcome.Fail(Localize("O item não está mais na mochila."));
        }

        var result = _currencyApplier.Use(item, use.CurrencyId, use.ChosenStat);
        return result.ModifiedItem is { } modifiedItem
            ? ActionOutcome.Complete(modifiedItem)
            : ActionOutcome.Fail(result.FailureReason);
    }

    private ActionOutcome Identify(IdentifyItem identification)
    {
        if (FindCarried(identification.ItemId) is not { } item)
        {
            return ActionOutcome.Fail(Localize("O item não está mais na mochila."));
        }

        if (!item.IsUnidentified)
        {
            return ActionOutcome.Fail(Localize("Este item já foi identificado."));
        }

        var identifiedItem = _lootGenerator.Identify(item);
        _character.RevealCarried(identifiedItem);
        _saveCharacter();
        return ActionOutcome.Complete(identifiedItem);
    }

    private ActionOutcome Forge(ForgeItems forge)
    {
        var ingredients = forge.ItemIds.Select(FindCarried).OfType<ItemInstance>().ToList();
        if (_forge.Forge(ingredients) is not { } forgedItem || !_character.TryExchange(ingredients, [forgedItem]))
        {
            return ActionOutcome.Fail(Localize("Não foi possível forjar. Nada mudou."));
        }

        var returnedGemCount = _character.ReturnGems(ingredients);
        _saveCharacter();
        return ActionOutcome.Complete(forgedItem) with { ReturnedGemCount = returnedGemCount };
    }

    private ActionOutcome Upgrade(UpgradeGem upgrade)
    {
        if (_catalog.FindGem(upgrade.GemId) is not { } gem || _socketer.FindUpgrade(gem) is not { } upgradedGem)
        {
            return ActionOutcome.Fail(Localize("Esta gema já está na qualidade máxima."));
        }

        var goldCost = _catalog.GemRules.UpgradeGoldCost;
        if (!_wallet.TryExchange(-goldCost))
        {
            return ActionOutcome.Fail(Localize($"Falta ouro: custa {goldCost:N0}."));
        }

        if (!_character.TryUpgradeGem(gem.Id, upgradedGem.Id, GemUpgradeRequiredCount))
        {
            _wallet.TryExchange(goldCost);
            return ActionOutcome.Fail(Localize($"Precisa de {GemUpgradeRequiredCount} {gem.Name}. O ouro voltou."));
        }

        _saveCharacter();
        return ActionOutcome.Complete();
    }

    private ActionOutcome RewardQuest(ClaimQuest claim)
    {
        if (_catalog.Quests.FindQuest(claim.QuestId) is not { } quest || !_character.Quests.CanClaim(quest))
        {
            return ActionOutcome.Fail(Localize("Esta recompensa não está disponível."));
        }

        var reward = quest.Reward;
        var item = reward.Equipment is { } equipment ? _questSupplier.Create(equipment) : null;
        if (item is not null && !_character.TryCollect(item))
        {
            return ActionOutcome.Fail(Localize("Libere um espaço na mochila para o equipamento."));
        }

        if (reward.EssenceId is { } essenceId && _character.CountCurrencyRoom(essenceId) < reward.EssenceAmount)
        {
            TakeBack(item);
            return ActionOutcome.Fail(Localize("Você já carrega o máximo desta essência."));
        }

        if (!_wallet.TryExchange(reward.Gold))
        {
            TakeBack(item);
            return ActionOutcome.Fail(Localize("Não foi possível guardar o ouro. Tente de novo."));
        }

        if (reward.EssenceId is { } rewardedEssenceId)
        {
            _character.Essences.TryAdd(rewardedEssenceId, reward.EssenceAmount);
        }

        _character.Quests.MarkClaimed([quest.Id]);
        _character.GainExperience(reward.Experience);
        _saveCharacter();
        return ActionOutcome.Complete(item);
    }

    private void TakeBack(ItemInstance? item)
    {
        if (item is not null)
        {
            _character.Discard(item);
        }
    }

    private ActionOutcome Restock()
    {
        _merchant.Restock();
        return ActionOutcome.From(MerchantResult.Completed);
    }

    private ActionOutcome EndVisit()
    {
        _merchant.EndVisit();
        return ActionOutcome.From(MerchantResult.Completed);
    }

    private ActionOutcome Sell(SellItems sale)
    {
        var items = sale.ItemIds.Distinct().Select(FindCarried).OfType<ItemInstance>().ToList();
        return ActionOutcome.From(_merchant.Sell(items));
    }

    private ActionOutcome Buy(BuyItem purchase)
    {
        var item = _merchant.SoldItems.Concat(_merchant.Stock).FirstOrDefault(offer => offer.Id == purchase.ItemId);
        return ActionOutcome.From(item is null ? MerchantResult.Failed : _merchant.Buy(item));
    }

    private ActionOutcome RemoveItemGems(RemoveGems removal)
    {
        return ActionOutcome.From(
            FindCarried(removal.ItemId) is { } item ? _merchant.RemoveGems(item) : MerchantResult.Failed);
    }

    private ActionOutcome BuyEffect(BuyEffectPotion purchase)
    {
        var potion = _catalog.EffectPotions.Find(purchase.PotionId);
        return ActionOutcome.From(potion is null ? MerchantResult.Failed : _merchant.BuyEffectPotion(potion));
    }

    private ActionOutcome BuyFromHunter(BuyHunterOffer purchase)
    {
        var offer = _catalog.Contracts.Offers.FirstOrDefault(candidate => candidate.Id == purchase.OfferId);
        if (offer is null || !Enum.IsDefined(purchase.Slot) || (offer.Kind == HunterOfferKind.TormentKey && _catalog.FindRiftBoss(purchase.BossId) is null))
        {
            return ActionOutcome.Fail(Localize("A Caçadora não tem mais essa oferta."));
        }

        var choice = new HunterChoice(purchase.Slot, purchase.BossId);
        if (_hunterShop.FindRejection(offer, choice) is { } rejection)
        {
            return ActionOutcome.Fail(rejection);
        }

        var item = _hunterShop.Buy(offer, choice);
        _saveCharacter();
        return ActionOutcome.Complete(item);
    }

    private ActionOutcome BuyTab()
    {
        return _stash.TryBuyTab(_wallet) ? ActionOutcome.Complete() : ActionOutcome.Fail(Localize("Não foi possível comprar a aba."));
    }

    private ActionOutcome RewardContract(CompleteContract completion)
    {
        var contract = new ContractBoard(_catalog)
            .CreateWeek(ContractWeek.FindCurrentKey())
            .FirstOrDefault(candidate => candidate.Id == completion.ContractId);
        if (contract is null)
        {
            return ActionOutcome.Fail(Localize("Este contrato não é desta semana."));
        }

        _wallet.EarnHunterMarks(contract.Marks);
        return ActionOutcome.Complete();
    }

    private ActionOutcome Collect(CollectLoot loot)
    {
        return new ActionOutcome { IsCompleted = true, Loot = loot.Sources.Select(CollectSource).ToList() };
    }

    private LootBundle CollectSource(LootSource source)
    {
        var bundle = _lootRoller.Roll(source, _character.Level);
        if (bundle.Experience > 0f)
        {
            _character.GainExperience(bundle.Experience);
        }

        if (bundle.FragmentBossId is { } bossId
            && !_character.BossFragments.TryAdd(UniqueRules.CreateFragmentId(bossId), bundle.FragmentCount))
        {
            bundle.FragmentCount = 0;
        }

        if (bundle.TormentKeyBossId is { } keyBossId
            && !_character.TormentKeys.TryAdd(TormentRules.FindKeyId(keyBossId), 1))
        {
            bundle.TormentKeyBossId = null;
        }

        return bundle;
    }

    private ItemInstance? FindCarried(Guid itemId) => _character.Inventory.FirstOrDefault(item => item.Id == itemId);
}
