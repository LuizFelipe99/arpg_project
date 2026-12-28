using System.Text.Json.Serialization;
using ArpgBase.Items;

namespace ArpgBase.Actions;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(UseCurrency), "useCurrency")]
[JsonDerivedType(typeof(IdentifyItem), "identifyItem")]
[JsonDerivedType(typeof(ForgeItems), "forgeItems")]
[JsonDerivedType(typeof(UpgradeGem), "upgradeGem")]
[JsonDerivedType(typeof(ClaimQuest), "claimQuest")]
[JsonDerivedType(typeof(RestockMerchant), "restockMerchant")]
[JsonDerivedType(typeof(EndMerchantVisit), "endMerchantVisit")]
[JsonDerivedType(typeof(SellItems), "sellItems")]
[JsonDerivedType(typeof(BuyItem), "buyItem")]
[JsonDerivedType(typeof(RemoveGems), "removeGems")]
[JsonDerivedType(typeof(BuyPotion), "buyPotion")]
[JsonDerivedType(typeof(BuyEffectPotion), "buyEffectPotion")]
[JsonDerivedType(typeof(ExchangeFragments), "exchangeFragments")]
[JsonDerivedType(typeof(BuyHunterOffer), "buyHunterOffer")]
[JsonDerivedType(typeof(BuyStashTab), "buyStashTab")]
[JsonDerivedType(typeof(CompleteContract), "completeContract")]
[JsonDerivedType(typeof(CollectLoot), "collectLoot")]
[JsonDerivedType(typeof(CreateCharacter), "createCharacter")]
[JsonDerivedType(typeof(DropItem), "dropItem")]
[JsonDerivedType(typeof(PickUpItem), "pickUpItem")]
[JsonDerivedType(typeof(OfferTrade), "offerTrade")]
[JsonDerivedType(typeof(CheckTrade), "checkTrade")]
[JsonDerivedType(typeof(CancelTrade), "cancelTrade")]
[JsonDerivedType(typeof(ListOnMarket), "listOnMarket")]
[JsonDerivedType(typeof(BuyFromMarket), "buyFromMarket")]
[JsonDerivedType(typeof(WithdrawFromMarket), "withdrawFromMarket")]
[JsonDerivedType(typeof(CollectMarketSales), "collectMarketSales")]
public abstract record GameAction;

public sealed record UseCurrency(Guid ItemId, string CurrencyId, StatType? ChosenStat = null) : GameAction;

public sealed record IdentifyItem(Guid ItemId) : GameAction;

public sealed record ForgeItems(IReadOnlyList<Guid> ItemIds) : GameAction;

public sealed record UpgradeGem(string GemId) : GameAction;

public sealed record ClaimQuest(string QuestId) : GameAction;

public sealed record RestockMerchant : GameAction;

public sealed record EndMerchantVisit : GameAction;

public sealed record SellItems(IReadOnlyList<Guid> ItemIds) : GameAction;

public sealed record BuyItem(Guid ItemId) : GameAction;

public sealed record RemoveGems(Guid ItemId) : GameAction;

public sealed record BuyPotion(PotionType Type) : GameAction;

public sealed record BuyEffectPotion(string PotionId) : GameAction;

public sealed record ExchangeFragments(string BossEnemyId) : GameAction;

public sealed record BuyHunterOffer(string OfferId, EquipmentSlot Slot, string BossId) : GameAction;

public sealed record BuyStashTab : GameAction;

public sealed record CompleteContract(string ContractId) : GameAction;

public sealed record CollectLoot(IReadOnlyList<LootSource> Sources) : GameAction;

public sealed record CreateCharacter(string Name, string ClassId) : GameAction;

public sealed record DropItem(Guid ItemId) : GameAction;

public sealed record PickUpItem(Guid ItemId) : GameAction;

public sealed record OfferTrade(
    Guid TradeId, IReadOnlyList<Guid> OfferedItemIds, IReadOnlyList<string> ExpectedItems) : GameAction;

public sealed record CheckTrade(Guid TradeId) : GameAction;

public sealed record CancelTrade(Guid TradeId) : GameAction;
