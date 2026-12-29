using ArpgBase.Core;

namespace ArpgBase.Items;

public sealed record MarketSuggestion(string Label, ItemDefinition? Base = null, StatType? Stat = null);

public sealed class MarketCatalog(GameCatalog catalog)
{
    private readonly IReadOnlyList<StatType> _stats = catalog.Affixes
        .Select(affix => affix.Range.Stat)
        .Concat(catalog.Items.SelectMany(item => item.ImplicitStats).Select(range => range.Stat))
        .Distinct()
        .ToList();

    public IReadOnlyList<MarketSuggestion> Suggest(string text)
    {
        var suggestions = ListStatSuggestions();
        if (!string.IsNullOrWhiteSpace(text))
        {
            suggestions = suggestions.Concat(catalog.Items.Select(item => new MarketSuggestion(item.Name, Base: item)));
        }

        var query = SearchText.Normalize(text);
        return suggestions
            .Where(suggestion => SearchText.Matches($"{suggestion.Label} {ToEnglish(suggestion.Label)}", text))
            .OrderByDescending(suggestion => SearchText.Normalize(suggestion.Label).StartsWith(query, StringComparison.Ordinal))
            .ThenBy(suggestion => suggestion.Stat is null)
            .ThenBy(suggestion => suggestion.Base?.IsExclusive ?? false)
            .ThenBy(suggestion => suggestion.Label, StringComparer.CurrentCulture)
            .ToList();
    }

    public IReadOnlyList<string> ListDefinitionIds(IReadOnlyCollection<string> baseIds, string? classId)
    {
        var characterClass = catalog.Classes.FirstOrDefault(candidate => candidate.Id == classId);
        return catalog.Items
            .Where(item => baseIds.Count == 0 || baseIds.Any(baseId => IsVersionOf(item, baseId)))
            .Where(item => characterClass is null || catalog.IsSameFamily(item.ClassId, characterClass))
            .Select(item => item.Id)
            .ToList();
    }

    private IEnumerable<MarketSuggestion> ListStatSuggestions()
    {
        return _stats.Select(stat => new MarketSuggestion(StatFormatter.GetLabel(stat), Stat: stat));
    }

    private bool IsVersionOf(ItemDefinition item, string baseId)
    {
        return item.Id == baseId
            || item.Unique?.BaseItemId == baseId
            || (catalog.FindItem(baseId) is { } baseItem && item.Build?.IsMadeFrom(item, baseItem) == true);
    }
}
