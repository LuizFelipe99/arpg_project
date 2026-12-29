namespace ArpgBase.Items;

public static class StatScaling
{
    private const float PowerGrowthPerLevel = 0.12f;
    private const float StartingPercentagePower = 0.4f;

    private static readonly HashSet<StatType> WholeNumberStats =
    [
        StatType.ProjectileCount,
        StatType.AllSkillLevels,
        StatType.FireSkillLevels,
        StatType.IceSkillLevels,
        StatType.LightningSkillLevels,
        StatType.DeathSkillLevels,
        StatType.PoisonSkillLevels,
        StatType.PhysicalSkillLevels,
        StatType.MinionSkeletons,
        StatType.MinionArchers,
        StatType.MinionMages
    ];

    public static float Scale(StatRange range, RarityDefinition rarity, int itemLevel, float baseValue)
    {
        if (WholeNumberStats.Contains(range.Stat))
        {
            return MathF.Round(baseValue);
        }

        if (!range.ScalesWithLevel)
        {
            return MathF.Round(baseValue * CalculatePercentagePower(range, itemLevel), 3);
        }

        return MathF.Max(1f, MathF.Round(baseValue * CalculatePower(rarity, itemLevel)));
    }

    public static float CalculatePower(RarityDefinition rarity, int itemLevel)
    {
        return (1f + PowerGrowthPerLevel * (itemLevel - 1)) * rarity.PowerMultiplier;
    }

    private static float CalculatePercentagePower(StatRange range, int itemLevel)
    {
        if (itemLevel >= range.FullPowerLevel)
        {
            return 1f;
        }

        var levelProgress = (itemLevel - 1f) / (range.FullPowerLevel - 1f);
        return StartingPercentagePower + (1f - StartingPercentagePower) * levelProgress;
    }

    public static float ScaleWithItemLevel(StatRange range, int itemLevel, float baseValue)
    {
        if (!range.ScalesWithLevel)
        {
            return MathF.Round(baseValue * CalculatePercentagePower(range, itemLevel), 3);
        }

        return MathF.Max(1f, MathF.Round(baseValue * (1f + PowerGrowthPerLevel * (itemLevel - 1))));
    }

    public static StatBounds CalculateBounds(StatRange range, RarityDefinition rarity, int itemLevel)
    {
        return new StatBounds(
            Scale(range, rarity, itemLevel, range.Minimum),
            Scale(range, rarity, itemLevel, range.Maximum));
    }
}
