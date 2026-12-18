using ArpgBase.World;

namespace ArpgBase.Items;

public sealed record TreasureDrop(
    int Level,
    DifficultyDefinition Difficulty,
    int ItemCount,
    LootQuality Quality,
    float GoldMultiplier,
    int EssenceRolls)
{
    public float ExtraRarityBonus { get; init; }
}
