using ArpgBase.Actions;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;

namespace ArpgBase.Authority;

public readonly record struct TradeParty(Guid AccountId, Guid CharacterId);

public sealed record ExchangeResult(CharacterSave Save, ActionOutcome Outcome);

public sealed class TradeClerk
{
    private const int MaximumOfferSize = 8;
    private const int MaximumFingerprintLength = 16_384;
    private const int GroundCapacityMargin = 8;
    private const string FullInventoryReason = "Sua mochila está cheia.";
    private const string MissingItemReason = "Um dos itens não está mais na mochila.";
    private const string MismatchReason = "A oferta mudou. Confiram os itens e confirmem de novo.";

    public async Task<ExchangeResult> DropAsync(CharacterSave save, DropItem drop, IItemExchange exchange)
    {
        if (TakeItems(save, [drop.ItemId]) is not { } taken)
        {
            return Refuse(save, MissingItemReason);
        }

        await exchange.PlaceOnGroundAsync(taken.Items[0]);
        return new ExchangeResult(taken.Save, ActionOutcome.Complete());
    }

    public async Task<ExchangeResult> PickUpAsync(CharacterSave save, PickUpItem pickUp, IItemExchange exchange)
    {
        if (save.Inventory.Count >= Character.InventoryCapacity + GroundCapacityMargin)
        {
            return Refuse(save, FullInventoryReason);
        }

        return await exchange.TakeFromGroundAsync(pickUp.ItemId) is { } item
            ? new ExchangeResult(GiveItems(save, [item]), ActionOutcome.Complete(item))
            : Refuse(save, "Este item não está mais no chão.");
    }

    public async Task<ExchangeResult> OfferAsync(
        CharacterSave save, TradeParty party, OfferTrade offer, IItemExchange exchange)
    {
        var hasValidOffer = offer.OfferedItemIds is { Count: <= MaximumOfferSize }
            && offer.ExpectedItems is { Count: <= MaximumOfferSize }
            && offer.ExpectedItems.All(fingerprint => fingerprint is { Length: <= MaximumFingerprintLength })
            && offer.OfferedItemIds.Count + offer.ExpectedItems.Count > 0;
        if (!hasValidOffer || TakeItems(save, offer.OfferedItemIds!) is not { } taken)
        {
            return Refuse(save, MissingItemReason);
        }

        if (taken.Save.Inventory.Count + offer.ExpectedItems!.Count > Character.InventoryCapacity)
        {
            return Refuse(save, FullInventoryReason);
        }

        if (await exchange.LockTradeAsync(offer.TradeId) is not { } partnerOffer)
        {
            await exchange.StoreTradeAsync(new TradeEscrow(
                offer.TradeId, party.AccountId, party.CharacterId, taken.Items, [.. offer.ExpectedItems]));
            return new ExchangeResult(taken.Save, ActionOutcome.Complete() with { IsWaitingForPartner = true });
        }

        var isAgreed = partnerOffer.AccountId != party.AccountId
            && partnerOffer.ReceivedItems is null
            && Matches(partnerOffer.ExpectedItems, taken.Items)
            && Matches(offer.ExpectedItems!, partnerOffer.OfferedItems);
        if (!isAgreed)
        {
            return Refuse(save, MismatchReason);
        }

        await exchange.StoreTradeAsync(partnerOffer with { ReceivedItems = taken.Items });
        return new ExchangeResult(GiveItems(taken.Save, partnerOffer.OfferedItems), ActionOutcome.Complete());
    }

    public async Task<ExchangeResult> CheckAsync(
        CharacterSave save, Guid accountId, Guid tradeId, bool isCancelling, IItemExchange exchange)
    {
        if (await exchange.LockTradeAsync(tradeId) is not { } trade || trade.AccountId != accountId)
        {
            return Refuse(save, "Esta troca não existe mais.");
        }

        if (trade.ReceivedItems is null && !isCancelling)
        {
            return new ExchangeResult(save, ActionOutcome.Complete() with { IsWaitingForPartner = true });
        }

        await exchange.RemoveTradeAsync(tradeId);
        return trade.ReceivedItems is { } receivedItems
            ? new ExchangeResult(GiveItems(save, receivedItems), ActionOutcome.Complete())
            : new ExchangeResult(
                GiveItems(save, trade.OfferedItems), ActionOutcome.Complete() with { FailureReason = "A troca foi cancelada." });
    }

    private static ExchangeResult Refuse(CharacterSave save, string reason) => new(save, ActionOutcome.Fail(reason));

    private static bool Matches(IReadOnlyCollection<string> expectedItems, IReadOnlyCollection<ItemInstance> items)
    {
        return expectedItems.Order().SequenceEqual(items.Select(ItemFingerprint.Create).Order());
    }

    private static CharacterSave GiveItems(CharacterSave save, IEnumerable<ItemInstance> items)
    {
        return save with { Inventory = [.. save.Inventory, .. items] };
    }

    private static (CharacterSave Save, List<ItemInstance> Items)? TakeItems(CharacterSave save, IReadOnlyList<Guid> itemIds)
    {
        var items = save.Inventory
            .Where(item => itemIds.Contains(item.Id) && !save.LockedItemIds.Contains(item.Id))
            .ToList();
        return items.Count == itemIds.Count
            ? (save with { Inventory = save.Inventory.Except(items).ToList() }, items)
            : null;
    }
}
