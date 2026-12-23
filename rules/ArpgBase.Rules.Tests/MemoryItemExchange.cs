using ArpgBase.Authority;
using ArpgBase.Items;

namespace ArpgBase.Rules.Tests;

public sealed class MemoryItemExchange : IItemExchange
{
    private readonly Dictionary<Guid, ItemInstance> _groundItems = [];
    private readonly Dictionary<Guid, TradeEscrow> _trades = [];

    public Task PlaceOnGroundAsync(ItemInstance item)
    {
        _groundItems[item.Id] = item;
        return Task.CompletedTask;
    }

    public Task<ItemInstance?> TakeFromGroundAsync(Guid itemId)
    {
        _groundItems.Remove(itemId, out var item);
        return Task.FromResult(item);
    }

    public Task<TradeEscrow?> LockTradeAsync(Guid tradeId) => Task.FromResult(_trades.GetValueOrDefault(tradeId));

    public Task StoreTradeAsync(TradeEscrow trade)
    {
        _trades[trade.Id] = trade;
        return Task.CompletedTask;
    }

    public Task RemoveTradeAsync(Guid tradeId)
    {
        _trades.Remove(tradeId);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<TradeEscrow>> ListTradesAsync(Guid accountId)
    {
        return Task.FromResult<IReadOnlyList<TradeEscrow>>(
            _trades.Values.Where(trade => trade.AccountId == accountId).ToList());
    }
}
