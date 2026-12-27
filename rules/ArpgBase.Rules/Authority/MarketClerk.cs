using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;

namespace ArpgBase.Authority;

public sealed class MarketClerk(GameCatalog catalog)
{
    private const string UnavailableReason = "Este anúncio não está mais à venda.";

    public async Task<ActionResult> RunAsync(
        AccountState state, Guid characterId, MarketAction action, IMarketBoard board, DateTimeOffset now)
    {
        var save = new Character(state.Characters[characterId], catalog).ToSave();
        var visit = new MarketVisit(state, characterId, save);
        return action switch
        {
            ListOnMarket listing => await ListAsync(visit, listing, board, now),
            BuyFromMarket purchase => await BuyAsync(visit, purchase, board, now),
            WithdrawFromMarket withdrawal => await WithdrawAsync(visit, withdrawal, board),
            CollectMarketSales => await CollectAsync(visit, board),
            _ => Refuse(visit, "Ação desconhecida.")
        };
    }

    private async Task<ActionResult> ListAsync(
        MarketVisit visit, ListOnMarket request, IMarketBoard board, DateTimeOffset now)
    {
        if (!AcceptsPrice(request))
        {
            return Refuse(visit, "O preço não é aceito.");
        }

        var item = visit.Save.Inventory.FirstOrDefault(candidate => candidate.Id == request.ItemId);
        if (item is null || visit.Save.LockedItemIds.Contains(item.Id))
        {
            return Refuse(visit, "O item precisa estar na mochila e sem cadeado.");
        }

        if (await board.CountUnsoldAsync(visit.State.AccountId) >= catalog.Market.MaximumListings)
        {
            return Refuse(visit, $"A conta pode ter até {catalog.Market.MaximumListings} anúncios.");
        }

        await board.AddAsync(new MarketListing(
            Guid.NewGuid(),
            visit.State.AccountId,
            visit.Save.Name,
            item,
            request.Price,
            now.AddDays(catalog.Market.ListingDays))
        {
            CurrencyId = request.CurrencyId
        });
        return Settle(Forget(visit, item.Id), TakeItem(visit.Save, item), 0L, ActionOutcome.Complete());
    }

    private async Task<ActionResult> BuyAsync(
        MarketVisit visit, BuyFromMarket request, IMarketBoard board, DateTimeOffset now)
    {
        if (await board.LockAsync(request.ListingId) is not { IsSold: false } listing || listing.ExpiresAt <= now)
        {
            return Refuse(visit, UnavailableReason);
        }

        if (listing.AccountId == visit.State.AccountId)
        {
            return Refuse(visit, "Este anúncio é seu. Use Retirar para pegar o item de volta.");
        }

        if (listing.Price != request.ExpectedPrice || listing.CurrencyId != request.ExpectedCurrencyId)
        {
            return Refuse(visit, "O preço não é mais esse. Atualize a lista.");
        }

        if (FindReceivingProblem(visit, listing.Item) is { } problem)
        {
            return Refuse(visit, problem);
        }

        if (listing.CurrencyId is { } currencyId)
        {
            return await PayWithCurrencyAsync(visit, listing, currencyId, board);
        }

        if (visit.State.Wallet.Gold < listing.Price)
        {
            return Refuse(visit, "Você não tem ouro suficiente.");
        }

        await board.MarkSoldAsync(listing.Id);
        return Settle(visit, GiveItem(visit.Save, listing.Item), -listing.Price, ActionOutcome.Complete(listing.Item));
    }

    private async Task<ActionResult> PayWithCurrencyAsync(
        MarketVisit visit, MarketListing listing, string currencyId, IMarketBoard board)
    {
        var buyer = new Character(visit.Save, catalog);
        if (!buyer.FindCurrencyPouch(currencyId).TryRemove(currencyId, (int)listing.Price))
        {
            return Refuse(visit, "Você não tem cristais suficientes. Pegue no baú se eles estiverem lá.");
        }

        await board.MarkSoldAsync(listing.Id);
        return Settle(visit, GiveItem(buyer.ToSave(), listing.Item), 0L, ActionOutcome.Complete(listing.Item));
    }

    private async Task<ActionResult> WithdrawAsync(MarketVisit visit, WithdrawFromMarket request, IMarketBoard board)
    {
        if (await board.LockAsync(request.ListingId) is not { } listing || listing.AccountId != visit.State.AccountId)
        {
            return Refuse(visit, "Este anúncio não existe mais.");
        }

        if (listing.IsSold)
        {
            return Refuse(visit, "Este item já foi vendido. Receba o pagamento da venda.");
        }

        if (FindReceivingProblem(visit, listing.Item) is { } problem)
        {
            return Refuse(visit, problem);
        }

        await board.RemoveAsync(listing.Id);
        return Settle(visit, GiveItem(visit.Save, listing.Item), 0L, ActionOutcome.Complete(listing.Item));
    }

    private async Task<ActionResult> CollectAsync(MarketVisit visit, IMarketBoard board)
    {
        var sales = await board.LockSalesAsync(visit.State.AccountId);
        if (sales.Count == 0)
        {
            return Refuse(visit, "Não há vendas para receber.");
        }

        var seller = new Character(visit.Save, catalog);
        var paidSales = sales.Where(sale => TryReceive(seller, sale)).ToList();
        if (paidSales.Count == 0)
        {
            return Refuse(visit, "Você já carrega o máximo destes cristais. Guarde alguns no baú.");
        }

        foreach (var sale in paidSales)
        {
            await board.RemoveAsync(sale.Id);
        }

        var gold = paidSales.Where(sale => sale.CurrencyId is null).Sum(sale => sale.Price);
        return Settle(visit, seller.ToSave(), gold, ActionOutcome.Complete());
    }

    private bool AcceptsPrice(ListOnMarket request)
    {
        if (request.CurrencyId is not { } currencyId)
        {
            return catalog.Market.Accepts(request.Price);
        }

        return catalog.FindCurrencyStackLimit(currencyId) is { } stackLimit
            && catalog.Market.Accepts(request.Price, stackLimit);
    }

    private static bool TryReceive(Character seller, MarketListing sale)
    {
        return sale.CurrencyId is not { } currencyId
            || seller.FindCurrencyPouch(currencyId).TryAdd(currencyId, (int)sale.Price);
    }

    private string? FindReceivingProblem(MarketVisit visit, ItemInstance item)
    {
        if (!catalog.Recognizes(item))
        {
            return "Este item não existe nesta versão do jogo.";
        }

        if (visit.State.ListItems().Any(ownedItem => ownedItem?.Id == item.Id))
        {
            return "Sua conta já tem este mesmo item.";
        }

        return new Character(visit.Save, catalog).IsInventoryFull ? "Sua mochila está cheia." : null;
    }

    private static ActionResult Refuse(MarketVisit visit, string reason) => new(visit.State, ActionOutcome.Fail(reason));

    private static ActionResult Settle(MarketVisit visit, CharacterSave changedSave, long gold, ActionOutcome outcome)
    {
        var wallet = visit.State.Wallet;
        var changedState = visit.State.WithCharacter(visit.CharacterId, changedSave) with
        {
            Wallet = wallet with { Gold = wallet.Gold + gold }
        };
        return new ActionResult(changedState, outcome, AccountChange.Compare(visit.Save, changedSave) with { Gold = gold });
    }

    private static MarketVisit Forget(MarketVisit visit, Guid itemId)
    {
        var ledger = visit.State.Ledger;
        var looseItems = ledger.LooseItems.Where(item => item.Id != itemId).ToList();
        return visit with { State = visit.State with { Ledger = ledger with { LooseItems = looseItems } } };
    }

    private static CharacterSave TakeItem(CharacterSave save, ItemInstance item)
    {
        return save with { Inventory = save.Inventory.Where(candidate => candidate.Id != item.Id).ToList() };
    }

    private static CharacterSave GiveItem(CharacterSave save, ItemInstance item)
    {
        return save with { Inventory = [.. save.Inventory, item] };
    }

    private sealed record MarketVisit(AccountState State, Guid CharacterId, CharacterSave Save);
}
