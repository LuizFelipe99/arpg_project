using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.Players;

namespace ArpgBase.Items;

public sealed class CurrencyApplier(
    Character character, GameCatalog catalog, EssenceCrafter crafter, AccountWallet wallet, Action saveCharacter)
{
    private static string NothingChangedText => Localize("Não foi possível usar. Nada mudou.");
    private static string PaymentFailure => Localize("Não foi possível pagar o ouro. Nada mudou.");
    private static string MissingEssenceFailure => Localize("O item ou a essência não estão mais na mochila. O ouro voltou.");
    private static string MissingGemFailure => Localize("O item ou a gema não estão mais na mochila. Nada mudou.");

    private readonly GemSocketer _socketer = new(catalog);

    public string? FindRejection(ItemInstance item, string currencyId)
    {
        if (character.FindCurrencyPouch(currencyId).Count(currencyId) == 0)
        {
            return Localize("Você não tem mais nenhuma.");
        }

        if (catalog.FindEssence(currencyId) is not { } essence)
        {
            return _socketer.FindSocketRejection(item);
        }

        if (crafter.FindRejection(item, essence) is { } rejection)
        {
            return rejection;
        }

        var goldCost = CalculateCost(item, currencyId);
        return wallet.Gold < goldCost ? Localize($"Falta ouro: custa {goldCost:N0}.") : null;
    }

    public long CalculateCost(ItemInstance item, string currencyId)
    {
        return catalog.FindEssence(currencyId) is { } essence
            ? catalog.Economy.CalculateEssenceCost(essence, item.ItemLevel)
            : 0L;
    }

    public IReadOnlyList<StatRoll> ListChoosableAffixes(ItemInstance item, string currencyId)
    {
        return catalog.FindEssence(currencyId) is { } essence ? crafter.ListChoosableAffixes(item, essence) : [];
    }

    public CurrencyUseResult Use(ItemInstance item, string currencyId, StatType? chosenStat = null)
    {
        if (FindRejection(item, currencyId) is { } rejection)
        {
            return CurrencyUseResult.Fail(rejection);
        }

        if (catalog.FindEssence(currencyId) is { } essence)
        {
            return UseEssence(item, essence, chosenStat);
        }

        return catalog.FindGem(currencyId) is { } gem ? SocketGem(item, gem) : CurrencyUseResult.Fail(NothingChangedText);
    }

    private CurrencyUseResult UseEssence(ItemInstance item, EssenceDefinition essence, StatType? chosenStat)
    {
        if (crafter.Apply(item, essence, chosenStat) is not { } modifiedItem)
        {
            return CurrencyUseResult.Fail(NothingChangedText);
        }

        var goldCost = CalculateCost(item, essence.Id);
        if (!wallet.TryExchange(-goldCost))
        {
            return CurrencyUseResult.Fail(PaymentFailure);
        }

        if (!character.TryApplyEssence(item, modifiedItem, essence.Id))
        {
            wallet.TryExchange(goldCost);
            return CurrencyUseResult.Fail(MissingEssenceFailure);
        }

        saveCharacter();
        return CurrencyUseResult.Succeed(modifiedItem);
    }

    private CurrencyUseResult SocketGem(ItemInstance item, GemDefinition gem)
    {
        if (_socketer.Socket(item, gem) is not { } socketedItem)
        {
            return CurrencyUseResult.Fail(NothingChangedText);
        }

        if (!character.TrySocketGem(item, socketedItem, gem.Id))
        {
            return CurrencyUseResult.Fail(MissingGemFailure);
        }

        saveCharacter();
        return CurrencyUseResult.Succeed(socketedItem);
    }
}

public sealed record CurrencyUseResult(ItemInstance? ModifiedItem, string FailureReason)
{
    public static CurrencyUseResult Succeed(ItemInstance modifiedItem) => new(modifiedItem, string.Empty);

    public static CurrencyUseResult Fail(string reason) => new(null, reason);
}
