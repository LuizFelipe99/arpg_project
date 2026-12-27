using ArpgBase.Core;
using ArpgBase.Items;

namespace ArpgBase.Interface;

public static class MarketTexts
{
    public static string DescribePrice(long price, string? currencyId, GameCatalog catalog)
    {
        return currencyId is not null && CurrencyDisplay.Find(currencyId, catalog) is { } currency
            ? $"{price:N0}× {currency.Name}"
            : Localize($"{price:N0} de ouro");
    }

    public static string DescribeAffixes(ItemInstance item, IReadOnlyList<AffixRequirement> affixes)
    {
        var searchedStats = affixes.Select(affix => affix.Stat).ToHashSet();
        return string.Join("  •  ", item.Stats.Where(roll => searchedStats.Contains(roll.Stat)).Select(StatFormatter.Describe));
    }

    public static string DescribeTimeLeft(DateTimeOffset expiresAt)
    {
        var timeLeft = expiresAt - DateTimeOffset.UtcNow;
        if (timeLeft <= TimeSpan.Zero)
        {
            return Localize("prazo encerrado");
        }

        return timeLeft.TotalHours >= 1d
            ? Localize($"faltam {timeLeft.Days}d {timeLeft.Hours}h")
            : Localize("falta menos de 1h");
    }
}
