using ArpgBase.Items;

namespace ArpgBase.World;

public enum MapMechanicKind
{
    GuardedChest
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

public sealed record MapMechanicRules(
    float MinimumDistanceRatio,
    IReadOnlyList<MapMechanicDefinition> Mechanics,
    GuardedChestRules GuardedChest);
