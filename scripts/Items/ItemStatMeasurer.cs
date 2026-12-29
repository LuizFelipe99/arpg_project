using ArpgBase.Core;

namespace ArpgBase.Items;

public sealed record MeasuredStat(StatRoll Roll, StatRange? Range, StatBounds? Bounds, AffixTier? Tier = null, bool IsImplicit = false);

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
            var implicitRange = definition.ImplicitStats.ElementAtOrDefault(statIndex);
            var isImplicit = implicitRange?.Stat == roll.Stat;
            var range = isImplicit
                ? implicitRange
                : TakeAffixRange(unusedAffixes, roll.Stat);
            var bounds = range is null ? null : StatScaling.CalculateBounds(range, rarity, item.ItemLevel);
            measuredStats.Add(new MeasuredStat(
                roll, range, bounds, isImplicit ? null : FindTier(bounds, roll, item.ItemLevel), isImplicit));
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

    private AffixTier? FindTier(StatBounds? bounds, StatRoll roll, int itemLevel)
    {
        return bounds is { HasSpread: true }
            ? catalog.AffixTiers.Find(itemLevel, bounds.MeasureQuality(roll.Value))
            : null;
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
