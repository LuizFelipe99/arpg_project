namespace ArpgBase.Items;

public static class StatScaling
{
    private const float PowerGrowthPerLevel = 0.12f;

    public static float Scale(StatRange range, RarityDefinition rarity, int itemLevel, float baseValue)
    {
        if (!range.ScalesWithLevel)
        {
            return MathF.Round(baseValue, 3);
        }

        var levelMultiplier = 1f + PowerGrowthPerLevel * (itemLevel - 1);
        return MathF.Max(1f, MathF.Round(baseValue * levelMultiplier * rarity.PowerMultiplier));
    }

    public static StatBounds CalculateBounds(StatRange range, RarityDefinition rarity, int itemLevel)
    {
        return new StatBounds(
            Scale(range, rarity, itemLevel, range.Minimum),
            Scale(range, rarity, itemLevel, range.Maximum));
    }
}
