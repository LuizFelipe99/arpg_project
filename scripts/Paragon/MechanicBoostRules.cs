using ArpgBase.World;

namespace ArpgBase.Paragon;

public sealed class MechanicBoostRules(MechanicBoost boost, Random random)
{
    public float WeighTier(GuardedChestRules rules, StrongboxTier tier)
    {
        var isCommonTier = rules.Tiers.Count == 0 || rules.Tiers[0] == tier;
        return isCommonTier ? tier.Weight : tier.Weight * (1f + boost.Rarity);
    }

    public StrongboxTier Apply(StrongboxTier tier)
    {
        return tier with
        {
            EnemiesPerWave = ScaleCount(tier.EnemiesPerWave, boost.Intensity),
            EnemiesAddedPerWave = ScaleCount(tier.EnemiesAddedPerWave, boost.Intensity),
            RewardItemCount = ScaleCount(tier.RewardItemCount, boost.Reward),
            GoldMultiplier = tier.GoldMultiplier * (1f + boost.Reward),
            EssenceRolls = ScaleCount(tier.EssenceRolls, boost.Reward)
        };
    }

    public AltarRules Apply(AltarRules rules)
    {
        return rules with { DurationSeconds = rules.DurationSeconds * (1f + boost.Intensity) };
    }

    public AltarOffer Apply(AltarOffer offer)
    {
        var baneScale = Math.Max(0f, 1f - boost.Reward);
        return offer with
        {
            Boon = offer.Boon with { Bonus = offer.Boon.Bonus * (1f + boost.Rarity) },
            Bane = offer.Bane with { Bonus = offer.Bane.Bonus * baneScale }
        };
    }

    public MiniBossRules Apply(MiniBossRules rules)
    {
        var treasureBonus = boost.Reward + boost.Intensity;
        return rules with
        {
            HealthMultiplier = rules.HealthMultiplier * (1f + boost.Intensity),
            DamageMultiplier = rules.DamageMultiplier * (1f + boost.Intensity),
            RewardItemCount = ScaleCount(rules.RewardItemCount, treasureBonus),
            GoldMultiplier = rules.GoldMultiplier * (1f + treasureBonus),
            EssenceRolls = ScaleCount(rules.EssenceRolls, treasureBonus)
        };
    }

    public TreasureMonsterRules Apply(TreasureMonsterRules rules)
    {
        return rules with
        {
            EscapeSeconds = rules.EscapeSeconds * (1f + boost.Intensity),
            RewardItemCount = ScaleCount(rules.RewardItemCount, boost.Reward),
            GoldMultiplier = rules.GoldMultiplier * (1f + boost.Reward),
            EssenceRolls = ScaleCount(rules.EssenceRolls, boost.Reward)
        };
    }

    private int ScaleCount(int count, float bonus)
    {
        if (bonus <= 0f)
        {
            return count;
        }

        var scaledCount = count * (1f + bonus);
        var wholeCount = (int)MathF.Floor(scaledCount);
        return random.NextSingle() < scaledCount - wholeCount ? wholeCount + 1 : wholeCount;
    }
}
