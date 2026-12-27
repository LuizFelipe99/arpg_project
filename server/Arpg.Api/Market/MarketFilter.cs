using System.Globalization;
using System.Text.Json;
using ArpgBase.Items;

namespace Arpg.Api.Market;

public sealed record MarketFilter(
    IReadOnlyList<string> BaseIds, IReadOnlyList<AffixRequirement> Affixes, IReadOnlyDictionary<string, long>? Budget)
{
    private const char BudgetSeparator = ':';
    private const string AnyItemPath = "exists($)";

    public string AffixPath => Affixes.Count == 0 ? AnyItemPath : string.Join(" && ", Affixes.Select(DescribePath));

    public string BudgetDocument => JsonSerializer.Serialize(Budget ?? new Dictionary<string, long>());

    public static MarketFilter? Parse(MarketQuery query)
    {
        var baseIds = query.Base ?? [];
        var affixes = (query.Affix ?? []).Select(AffixRequirement.Parse).OfType<AffixRequirement>().ToList();
        if (baseIds.Length > MarketRules.MaximumFilterCount
            || affixes.Count > MarketRules.MaximumFilterCount
            || affixes.Count != (query.Affix?.Length ?? 0))
        {
            return null;
        }

        if (query.Budget is not { Length: > 0 } budgetTexts)
        {
            return new MarketFilter(baseIds, affixes, null);
        }

        return ParseBudget(budgetTexts) is { } budget ? new MarketFilter(baseIds, affixes, budget) : null;
    }

    private static string DescribePath(AffixRequirement affix)
    {
        var minimum = affix.Minimum.ToString(CultureInfo.InvariantCulture);
        return $"exists($.stats[*] ? (@.stat == \"{affix.Stat}\" && @.value >= {minimum}))";
    }

    private static Dictionary<string, long>? ParseBudget(string[] texts)
    {
        if (texts.Length > MarketRules.MaximumBudgetCount)
        {
            return null;
        }

        var budget = new Dictionary<string, long>();
        foreach (var text in texts)
        {
            var parts = text.Split(BudgetSeparator);
            if (parts.Length != 2
                || parts[0].Any(char.IsControl)
                || !long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var amount))
            {
                return null;
            }

            budget[parts[0]] = amount;
        }

        return budget;
    }
}
