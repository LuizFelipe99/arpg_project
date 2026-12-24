using Arpg.Api.Persistence;
using ArpgBase.Authority;
using ArpgBase.Items;
using Microsoft.EntityFrameworkCore;

namespace Arpg.Api.Saves;

public sealed class DatabaseItemExchange(ArpgDatabase database, TimeProvider clock) : IItemExchange
{
    private static readonly TimeSpan GroundLifetime = TimeSpan.FromMinutes(20);

    public async Task PlaceOnGroundAsync(ItemInstance item)
    {
        var now = clock.GetUtcNow();
        await database.GroundItems.Where(groundItem => groundItem.ExpiresAt < now).ExecuteDeleteAsync();
        database.GroundItems.Add(new GroundItem
        {
            Id = item.Id,
            Content = SaveDocuments.Write(item),
            ExpiresAt = now + GroundLifetime
        });
    }

    public async Task<ItemInstance?> TakeFromGroundAsync(Guid itemId)
    {
        var groundItem = await database.GroundItems
            .FromSql($"SELECT * FROM ground_items WHERE id = {itemId} FOR UPDATE")
            .SingleOrDefaultAsync();
        if (groundItem is null)
        {
            return null;
        }

        database.GroundItems.Remove(groundItem);
        return SaveDocuments.Read<ItemInstance>(groundItem.Content);
    }

    public async Task<TradeEscrow?> LockTradeAsync(Guid tradeId)
    {
        await database.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({tradeId.ToString()}, 0))");
        var trade = await database.Trades.SingleOrDefaultAsync(entry => entry.Id == tradeId);
        return trade is null ? null : SaveDocuments.Read<TradeEscrow>(trade.Content);
    }

    public async Task StoreTradeAsync(TradeEscrow trade)
    {
        var content = SaveDocuments.Write(trade);
        if (await database.Trades.FindAsync(trade.Id) is { } storedTrade)
        {
            storedTrade.Content = content;
            return;
        }

        database.Trades.Add(new StoredTrade
        {
            Id = trade.Id,
            AccountId = trade.AccountId,
            Content = content,
            CreatedAt = clock.GetUtcNow()
        });
    }

    public async Task RemoveTradeAsync(Guid tradeId)
    {
        if (await database.Trades.FindAsync(tradeId) is { } trade)
        {
            database.Trades.Remove(trade);
        }
    }

    public async Task<IReadOnlyList<TradeEscrow>> ListTradesAsync(Guid accountId)
    {
        var tradeIds = await database.Trades
            .Where(trade => trade.AccountId == accountId)
            .OrderBy(trade => trade.Id)
            .Select(trade => trade.Id)
            .ToListAsync();
        var trades = new List<TradeEscrow>();
        foreach (var tradeId in tradeIds)
        {
            if (await LockTradeAsync(tradeId) is { } trade)
            {
                trades.Add(trade);
            }
        }

        return trades;
    }
}
