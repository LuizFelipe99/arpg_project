namespace ArpgBase.Items;

public sealed record LootFilterRules(
    IReadOnlyList<string> HiddenRarityIds,
    IReadOnlyList<StatType> WantedStats,
    int MinimumStatQualityPercent)
{
    public const int MaximumQualityPercent = 100;

    public static LootFilterRules ShowEverything { get; } = new([], [], 0);

    public bool IsShowingRarity(string rarityId) => !HiddenRarityIds.Contains(rarityId);

    public bool IsWanting(StatType stat) => WantedStats.Contains(stat);

    public bool Allows(RarityDefinition rarity, IEnumerable<MeasuredStat> measuredStats)
    {
        if (rarity.IsAlwaysShownOnGround)
        {
            return true;
        }

        if (!IsShowingRarity(rarity.Id))
        {
            return false;
        }

        if (WantedStats.Count == 0)
        {
            return true;
        }

        return measuredStats.Any(IsWantedRoll);
    }

    public LootFilterRules WithRarity(string rarityId, bool isShown)
    {
        var otherRarityIds = HiddenRarityIds.Where(hiddenId => hiddenId != rarityId);
        var hiddenRarityIds = isShown ? otherRarityIds : otherRarityIds.Append(rarityId);
        return this with { HiddenRarityIds = hiddenRarityIds.ToList() };
    }

    public LootFilterRules WithStat(StatType stat, bool isWanted)
    {
        var otherStats = WantedStats.Where(wantedStat => wantedStat != stat);
        var wantedStats = isWanted ? otherStats.Append(stat) : otherStats;
        return this with { WantedStats = wantedStats.ToList() };
    }

    public LootFilterRules WithMinimumStatQuality(int qualityPercent)
    {
        return this with { MinimumStatQualityPercent = Math.Clamp(qualityPercent, 0, MaximumQualityPercent) };
    }

    private bool IsWantedRoll(MeasuredStat measured)
    {
        if (!IsWanting(measured.Roll.Stat))
        {
            return false;
        }

        var quality = measured.Bounds?.MeasureQuality(measured.Roll.Value) ?? 1f;
        return MathF.Round(quality * MaximumQualityPercent) >= MinimumStatQualityPercent;
    }
}
