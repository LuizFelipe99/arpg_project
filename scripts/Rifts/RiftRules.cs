using ArpgBase.Items;

namespace ArpgBase.Rifts;

public sealed record RiftTier(int MinimumLevel, int Count);

public sealed record RiftReward(
    int ItemCount,
    int BonusItemCountInTime,
    LootQuality Quality,
    float GoldMultiplier,
    int EssenceRolls);

public sealed record RiftModifierDefinition(
    string Id,
    string Name,
    string Description,
    float MonsterSpeedMultiplier = 1f,
    float MonsterHealthMultiplier = 1f,
    float MonsterDamageMultiplier = 1f,
    float PlayerHealingMultiplier = 1f,
    float EliteChanceMultiplier = 1f,
    float ResistanceBonus = 0f);

public sealed record RiftRules(
    string RequiredDifficultyId,
    string ColorHex,
    int MonsterLevel,
    int MonsterLevelPerRiftLevel,
    int MaximumMonsterLevel,
    float HealthGrowthPerLevel,
    float BossHealthGrowthPerLevel,
    float DamageGrowthPerLevel,
    float ExperienceBonusPerLevel,
    float RarityBonusPerLevel,
    float MaximumRarityBonus,
    float UniqueChanceBonus,
    float TimeLimitSeconds,
    float DeathPenaltySeconds,
    float ProgressRequiredRatio,
    int NormalProgress,
    int EliteProgress,
    float PackCountMultiplier,
    float EliteChanceBonus,
    int EnemyTypeCount,
    float MechanicMinimumDistanceRatio,
    IReadOnlyList<RiftTier> MechanicTiers,
    IReadOnlyList<RiftTier> ModifierTiers,
    RiftReward CompletionReward,
    IReadOnlyList<RiftModifierDefinition> Modifiers)
{
    public int CountMechanics(int level) => CountFor(MechanicTiers, level);

    public int CountModifiers(int level) => CountFor(ModifierTiers, level);

    public int FindFirstModifierLevel() => ModifierTiers.Select(tier => tier.MinimumLevel).DefaultIfEmpty(0).Min();

    private static int CountFor(IReadOnlyList<RiftTier> tiers, int level)
    {
        return tiers.Where(tier => level >= tier.MinimumLevel).Select(tier => tier.Count).DefaultIfEmpty(0).Max();
    }
}
