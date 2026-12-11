namespace ArpgBase.Items;

public enum PotionType
{
    Health,
    Mana
}

public sealed record PotionDefinition(
    PotionType Type,
    string Name,
    string IconPath,
    string ColorHex,
    float RestoredFraction,
    float Cooldown,
    float DropChance,
    int Capacity,
    int TownRefill,
    float Price,
    StatType RestorationStat,
    StatType CapacityStat);
