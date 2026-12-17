using ArpgBase.Items;

namespace ArpgBase.World;

public enum MapMechanicKind
{
    GuardedChest,
    Altar,
    MiniBoss,
    TreasureMonster
}

public sealed record MapMechanicDefinition(
    string Id,
    MapMechanicKind Kind,
    string Name,
    int Act,
    string ZoneId,
    string? MinimumDifficultyId,
    string ColorHex,
    string Description);

public sealed record GuardedChestRules(
    int WaveCount,
    int EnemiesPerWave,
    int EnemiesAddedPerWave,
    float EliteChance,
    float NextWaveDelaySeconds,
    int MinimumSpawnDistance,
    int MaximumSpawnDistance,
    float SpawnArcDegrees,
    int RewardItemCount,
    LootQuality RewardQuality,
    float GoldMultiplier,
    int EssenceRolls)
{
    public int CountEnemies(int waveIndex) => EnemiesPerWave + EnemiesAddedPerWave * waveIndex;
}

public sealed record AltarEffect(StatType Stat, float Bonus);

public sealed record AltarOffer(string Name, AltarEffect Boon, AltarEffect Bane);

public sealed record AltarRules(
    float DurationSeconds,
    string BoonColorHex,
    string BaneColorHex,
    IReadOnlyList<AltarOffer> Offers);

public sealed record MiniBossRules(
    string Title,
    float HealthMultiplier,
    float DamageMultiplier,
    float SlamIntervalSeconds,
    float SlamDelaySeconds,
    float SlamRadius,
    float SlamDamageMultiplier,
    int RewardItemCount,
    LootQuality RewardQuality,
    float GoldMultiplier,
    int EssenceRolls);

public sealed record TreasureMonsterRules(
    string Title,
    float HealthMultiplier,
    float FleeSpeedMultiplier,
    float EscapeSeconds,
    int RewardItemCount,
    LootQuality RewardQuality,
    float GoldMultiplier,
    int EssenceRolls);

public sealed record MapMechanicRules(
    float MinimumDistanceRatio,
    IReadOnlyList<MapMechanicDefinition> Mechanics,
    GuardedChestRules GuardedChest,
    AltarRules Altar,
    MiniBossRules MiniBoss,
    TreasureMonsterRules TreasureMonster);
