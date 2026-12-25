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
        if (!catalog.Market.Accepts(request.Price))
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
            now.AddDays(catalog.Market.ListingDays)));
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

        if (listing.Price != request.ExpectedPrice)
        {
            return Refuse(visit, "O preço não é mais esse. Atualize a lista.");
        }

        if (visit.State.Wallet.Gold < listing.Price)
        {
            return Refuse(visit, "Você não tem ouro suficiente.");
        }

        if (FindReceivingProblem(visit, listing.Item) is { } problem)
        {
            return Refuse(visit, problem);
        }

        await board.MarkSoldAsync(listing.Id);
        return Settle(visit, GiveItem(visit.Save, listing.Item), -listing.Price, ActionOutcome.Complete(listing.Item));
    }

    private async Task<ActionResult> WithdrawAsync(MarketVisit visit, WithdrawFromMarket request, IMarketBoard board)
    {
        if (await board.LockAsync(request.ListingId) is not { } listing || listing.AccountId != visit.State.AccountId)
        {
            return Refuse(visit, "Este anúncio não existe mais.");
        }

        if (listing.IsSold)
        {
            return Refuse(visit, "Este item já foi vendido. Receba o ouro da venda.");
        }

        if (FindReceivingProblem(visit, listing.Item) is { } problem)
        {
            return Refuse(visit, problem);
        }

        await board.RemoveAsync(listing.Id);
        return Settle(visit, GiveItem(visit.Save, listing.Item), 0L, ActionOutcome.Complete(listing.Item));
    }

    private static async Task<ActionResult> CollectAsync(MarketVisit visit, IMarketBoard board)
    {
        var gold = await board.TakeSalesAsync(visit.State.AccountId);
        return gold > 0L
            ? Settle(visit, visit.Save, gold, ActionOutcome.Complete())
            : Refuse(visit, "Não há ouro de vendas para receber.");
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
