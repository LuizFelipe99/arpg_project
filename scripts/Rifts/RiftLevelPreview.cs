namespace ArpgBase.Rifts;

public sealed record RiftLevelPreview(
    int Level,
    int MonsterLevel,
    float HealthBonus,
    float DamageBonus,
    float RarityBonus,
    float TimeLimitSeconds,
    int ModifierCount,
    int MechanicCount);
