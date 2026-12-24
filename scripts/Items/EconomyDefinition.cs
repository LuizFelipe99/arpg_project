namespace ArpgBase.Items;

public sealed record EconomyDefinition(
    float GoldDropChance,
    float GoldPerDrop,
    float GoldVariation,
    float GrowthPerLevel,
    float EliteGoldMultiplier,
    float BossGoldMultiplier,
    float PurchaseMultiplier,
    int StockSize)
{
    public float CalculateGrowth(int level) => 1f + GrowthPerLevel * (level - 1);

    public long CalculateGold(int level, float multiplier, Random random)
    {
        var variation = 1f + (random.NextSingle() * 2f - 1f) * GoldVariation;
        return RoundPrice(GoldPerDrop * CalculateGrowth(level) * multiplier * variation);
    }

    public long CalculateSalePrice(RarityDefinition rarity, int itemLevel)
    {
        return RoundPrice(rarity.SaleValue * CalculateGrowth(itemLevel));
    }

    public long CalculatePurchasePrice(RarityDefinition rarity, int itemLevel)
    {
        return RoundPrice(rarity.SaleValue * CalculateGrowth(itemLevel) * PurchaseMultiplier);
    }

    public long CalculatePotionPrice(PotionDefinition potion, int characterLevel)
    {
        return RoundPrice(potion.Price * CalculateGrowth(characterLevel));
    }

    public long CalculateEssenceCost(EssenceDefinition essence, int itemLevel)
    {
        return RoundPrice(essence.GoldCost * CalculateGrowth(itemLevel));
    }

    private static long RoundPrice(float price) => Math.Max(1L, (long)MathF.Round(price));
}
