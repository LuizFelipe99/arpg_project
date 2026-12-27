using ArpgBase.Items;

namespace ArpgBase.Interface;

public static class MarketBudget
{
    public static IReadOnlyDictionary<string, long> Describe(MarketServices services)
    {
        var budget = new Dictionary<string, long> { [MarketRules.GoldId] = services.Wallet.Gold };
        foreach (var (currencyId, count) in services.Character.Essences.Counts.Concat(services.Character.Gems.Counts))
        {
            budget[currencyId] = count;
        }

        return budget;
    }

    public static long Count(MarketServices services, string? currencyId)
    {
        return currencyId is null
            ? services.Wallet.Gold
            : services.Character.FindCurrencyPouch(currencyId).Count(currencyId);
    }
}
