using ArpgBase.Items;

namespace ArpgBase.Authority;

public sealed record TradeEscrow(
    Guid Id, Guid AccountId, Guid CharacterId, List<ItemInstance> OfferedItems, List<string> ExpectedItems)
{
    public List<ItemInstance>? ReceivedItems { get; init; }
}

public interface IItemExchange
{
    Task PlaceOnGroundAsync(ItemInstance item);

    Task<ItemInstance?> TakeFromGroundAsync(Guid itemId);

    Task<TradeEscrow?> LockTradeAsync(Guid tradeId);

    Task StoreTradeAsync(TradeEscrow trade);

    Task RemoveTradeAsync(Guid tradeId);

    Task<IReadOnlyList<TradeEscrow>> ListTradesAsync(Guid accountId);
}
