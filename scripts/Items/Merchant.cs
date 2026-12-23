using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.Players;

namespace ArpgBase.Items;

public sealed class Merchant(
    GameCatalog catalog,
    LootGenerator lootGenerator,
    AccountWallet wallet,
    Character character,
    Action saveCharacter,
    Random random)
{
    public const int RepurchaseCapacity = Character.InventoryCapacity;

    private readonly List<ItemInstance> _stock = [];
    private readonly List<ItemInstance> _soldItems = [];
    private readonly Dictionary<Guid, long> _agreedPrices = [];

    public event Action? Changed;

    public event Action? CustomerChanged
    {
        add => character.Changed += value;
        remove => character.Changed -= value;
    }

    public IReadOnlyList<ItemInstance> Stock => _stock;
    public IReadOnlyList<ItemInstance> SoldItems => _soldItems;

    public MerchantSave ToSave()
    {
        return new MerchantSave
        {
            Stock = [.. _stock],
            SoldItems = [.. _soldItems],
            AgreedPrices = new Dictionary<Guid, long>(_agreedPrices)
        };
    }

    public void Load(MerchantSave save)
    {
        _stock.Clear();
        _stock.AddRange(save.Stock);
        _soldItems.Clear();
        _soldItems.AddRange(save.SoldItems);
        _agreedPrices.Clear();
        foreach (var (itemId, price) in save.AgreedPrices)
        {
            _agreedPrices[itemId] = price;
        }

        Changed?.Invoke();
    }

    public void Restock()
    {
        _stock.Clear();
        var offeredGroups = catalog.Items
            .Where(definition => !definition.IsExclusive && character.CanUse(definition))
            .GroupBy(definition => definition.Slot)
            .OrderBy(_ => random.Next())
            .Take(catalog.Economy.StockSize);
        foreach (var group in offeredGroups)
        {
            _stock.Add(CreateOffer(group.ToList()));
        }

        Changed?.Invoke();
    }

    public void EndVisit()
    {
        _soldItems.Clear();
        _agreedPrices.Clear();
        Changed?.Invoke();
    }

    public long GetSalePrice(ItemInstance item)
    {
        return _agreedPrices.TryGetValue(item.Id, out var agreedPrice)
            ? agreedPrice
            : catalog.Economy.CalculateSalePrice(catalog.GetRarity(item.RarityId), item.ItemLevel);
    }

    public long GetPurchasePrice(ItemInstance item)
    {
        return _agreedPrices.TryGetValue(item.Id, out var agreedPrice)
            ? agreedPrice
            : catalog.Economy.CalculatePurchasePrice(catalog.GetRarity(item.RarityId), item.ItemLevel);
    }

    public int CountPotions(PotionDefinition potion) => character.CountPotions(potion.Type);

    public int GetPotionCapacity(PotionDefinition potion) => character.GetPotionCapacity(potion);

    public bool CanCarryMore(PotionDefinition potion) => !character.IsPotionPouchFull(potion);

    public long GetPotionPrice(PotionDefinition potion)
    {
        return catalog.Economy.CalculatePotionPrice(potion, character.Level);
    }

    public IReadOnlyList<ItemInstance> FindBulkItems()
    {
        return character.Inventory
            .Where(item => catalog.GetRarity(item.RarityId).IsSoldInBulk && !_agreedPrices.ContainsKey(item.Id))
            .ToList();
    }

    public MerchantResult Sell(IReadOnlyCollection<ItemInstance> items)
    {
        var pricesById = items.ToDictionary(item => item.Id, GetSalePrice);
        var canSell = items.Count > 0 && items.All(character.Inventory.Contains);
        if (!canSell || !wallet.TryExchange(pricesById.Values.Sum()))
        {
            return MerchantResult.Failed;
        }

        foreach (var item in items)
        {
            _agreedPrices[item.Id] = pricesById[item.Id];
            RememberSale(item);
        }

        character.TryExchange(items, []);
        saveCharacter();
        Changed?.Invoke();
        return MerchantResult.Completed;
    }

    public int CountFragments(string bossEnemyId) => character.BossFragments.Count(UniqueRules.CreateFragmentId(bossEnemyId));

    public IReadOnlyList<string> ListFragmentBosses()
    {
        return catalog.UniqueRules.Items
            .Select(unique => unique.BossEnemyId)
            .Distinct()
            .Where(bossId => character.BossFragments.Count(UniqueRules.CreateFragmentId(bossId)) > 0)
            .ToList();
    }

    private List<ItemDefinition> FindExchangeChoices(string bossEnemyId)
    {
        var familyUniques = catalog.FindBossUniques(bossEnemyId).Where(character.CanUse).ToList();
        var specializationUniques = familyUniques.Where(unique => unique.ClassId == character.Class.Id).ToList();
        return specializationUniques.Count > 0 ? specializationUniques : familyUniques;
    }

    public MerchantResult ExchangeFragments(string bossEnemyId)
    {
        var fragmentId = UniqueRules.CreateFragmentId(bossEnemyId);
        var requiredCount = catalog.UniqueRules.FragmentsPerExchange;
        var classUniques = FindExchangeChoices(bossEnemyId);
        if (classUniques.Count == 0 || character.BossFragments.Count(fragmentId) < requiredCount)
        {
            return MerchantResult.Failed;
        }

        if (character.IsInventoryFull)
        {
            return MerchantResult.NoRoom;
        }

        var definition = classUniques[random.Next(classUniques.Count)];
        var uniqueItem = lootGenerator.Create(definition, catalog.UniqueRarity, character.Level);
        if (!character.BossFragments.TryRemove(fragmentId, requiredCount) || !character.TryCollect(uniqueItem))
        {
            return MerchantResult.Failed;
        }

        saveCharacter();
        Changed?.Invoke();
        return MerchantResult.Completed;
    }

    public long GetGemRemovalPrice(ItemInstance item)
    {
        return item.SocketedGems.Count * catalog.GemRules.SocketRemovalGoldCost;
    }

    public MerchantResult RemoveGems(ItemInstance item)
    {
        var price = GetGemRemovalPrice(item);
        if (price == 0 || !character.Inventory.Contains(item))
        {
            return MerchantResult.Failed;
        }

        if (wallet.Gold < price)
        {
            return MerchantResult.NotEnoughGold;
        }

        if (!wallet.TryExchange(-price))
        {
            return MerchantResult.Failed;
        }

        if (!character.TryUnsocketGems(item, item with { Gems = [] }))
        {
            wallet.TryExchange(price);
            return MerchantResult.NoRoom;
        }

        saveCharacter();
        Changed?.Invoke();
        return MerchantResult.Completed;
    }

    public MerchantResult Buy(ItemInstance item)
    {
        var origin = _soldItems.Contains(item) ? _soldItems : _stock;
        var price = GetPurchasePrice(item);
        if (!origin.Contains(item))
        {
            return MerchantResult.Failed;
        }

        if (wallet.Gold < price)
        {
            return MerchantResult.NotEnoughGold;
        }

        if (!character.TryCollect(item))
        {
            return MerchantResult.NoRoom;
        }

        if (!wallet.TryExchange(-price))
        {
            character.Discard(item);
            return MerchantResult.Failed;
        }

        _agreedPrices[item.Id] = price;
        origin.Remove(item);
        saveCharacter();
        Changed?.Invoke();
        return MerchantResult.Completed;
    }

    public bool OwnsEffectPotion(EffectPotionDefinition potion) => character.PotionBelt.Owns(potion);

    public MerchantResult BuyEffectPotion(EffectPotionDefinition potion)
    {
        if (OwnsEffectPotion(potion))
        {
            return MerchantResult.Failed;
        }

        if (wallet.Gold < potion.Price)
        {
            return MerchantResult.NotEnoughGold;
        }

        if (!wallet.TryExchange(-potion.Price))
        {
            return MerchantResult.Failed;
        }

        character.PotionBelt.Unlock(potion);
        saveCharacter();
        Changed?.Invoke();
        return MerchantResult.Completed;
    }

    public MerchantResult BuyPotion(PotionDefinition potion)
    {
        if (character.IsPotionPouchFull(potion))
        {
            return MerchantResult.NoRoom;
        }

        var price = GetPotionPrice(potion);
        if (wallet.Gold < price)
        {
            return MerchantResult.NotEnoughGold;
        }

        if (!wallet.TryExchange(-price))
        {
            return MerchantResult.Failed;
        }

        character.TryAddPotion(potion);
        saveCharacter();
        Changed?.Invoke();
        return MerchantResult.Completed;
    }

    private ItemInstance CreateOffer(List<ItemDefinition> definitions)
    {
        var rarity = random.PickWeighted(catalog.Rarities, candidate => candidate.StockWeight);
        return lootGenerator.Create(definitions[random.Next(definitions.Count)], rarity, character.Level);
    }

    private void RememberSale(ItemInstance item)
    {
        _soldItems.Insert(0, item);
        if (_soldItems.Count <= RepurchaseCapacity)
        {
            return;
        }

        _soldItems.RemoveAt(RepurchaseCapacity);
    }
}
