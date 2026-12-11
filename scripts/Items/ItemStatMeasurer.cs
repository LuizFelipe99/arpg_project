using ArpgBase.Core;

namespace ArpgBase.Items;

public sealed record MeasuredStat(StatRoll Roll, StatRange? Range, StatBounds? Bounds);

public sealed class ItemStatMeasurer(GameCatalog catalog)
{
    public IReadOnlyList<MeasuredStat> Measure(ItemInstance item)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var rarity = catalog.GetRarity(item.RarityId);
        var unusedAffixes = catalog.Affixes.Where(affix => affix.CanRollOn(definition)).ToList();
        var measuredStats = new List<MeasuredStat>();
        for (var statIndex = 0; statIndex < item.Stats.Count; statIndex++)
        {
            var roll = item.Stats[statIndex];
            var range = statIndex == 0 && roll.Stat == definition.BaseStat.Stat
                ? definition.BaseStat
                : TakeAffixRange(unusedAffixes, roll.Stat);
            var bounds = range is null ? null : StatScaling.CalculateBounds(range, rarity, item.ItemLevel);
            measuredStats.Add(new MeasuredStat(roll, range, bounds));
        }

        return measuredStats;
    }

    public static float? CalculateItemQuality(IEnumerable<MeasuredStat> measuredStats)
    {
        var qualities = measuredStats
            .Where(measured => measured.Bounds is { HasSpread: true })
            .Select(measured => measured.Bounds!.MeasureQuality(measured.Roll.Value))
            .ToList();
        return qualities.Count == 0 ? null : qualities.Average();
    }

    private static StatRange? TakeAffixRange(List<AffixDefinition> unusedAffixes, StatType stat)
    {
        var affix = unusedAffixes.FirstOrDefault(candidate => candidate.Range.Stat == stat);
        if (affix is null)
        {
            return null;
        }

        unusedAffixes.Remove(affix);
        return affix.Range;
    }
}
