using ArpgBase.Core;

namespace ArpgBase.Items;

public sealed class AffixTierTable(IEnumerable<AffixTier> tiers)
{
    private readonly List<AffixTier> _tiers = tiers.OrderBy(tier => tier.Number).ToList();

    public AffixTier FindHighest(int itemLevel) => ListUnlocked(itemLevel)[^1];

    public AffixTier Find(int itemLevel, float quality)
    {
        var unlockedTiers = ListUnlocked(itemLevel);
        var tierIndex = (int)MathF.Floor(quality * unlockedTiers.Count);
        return unlockedTiers[Math.Clamp(tierIndex, 0, unlockedTiers.Count - 1)];
    }

    public float RollQuality(int itemLevel, float minimumQuality, Random random)
    {
        var unlockedTiers = ListUnlocked(itemLevel);
        var firstTierIndex = Math.Min((int)MathF.Floor(minimumQuality * unlockedTiers.Count), unlockedTiers.Count - 1);
        var tier = random.PickWeighted(unlockedTiers.Skip(firstTierIndex).ToList(), candidate => candidate.Weight);
        var tierIndex = unlockedTiers.IndexOf(tier);
        var lowestQuality = Math.Max(minimumQuality, tierIndex / (float)unlockedTiers.Count);
        var highestQuality = (tierIndex + 1f) / unlockedTiers.Count;
        return lowestQuality + (highestQuality - lowestQuality) * random.NextSingle();
    }

    private List<AffixTier> ListUnlocked(int itemLevel)
    {
        return _tiers.Where((tier, index) => index == 0 || itemLevel >= tier.MinimumItemLevel).ToList();
    }
}
