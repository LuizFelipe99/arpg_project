namespace ArpgBase.World;

public sealed record DifficultyDefinition(
    string Id,
    string Name,
    string ColorHex,
    int LevelBonus,
    float HealthMultiplier,
    float BossHealthMultiplier,
    float DamageMultiplier,
    float ExperienceMultiplier,
    float RarityBonus,
    float ResistanceBonus = 0f,
    float MonsterSpeedMultiplier = 1f)
{
    public int GetLevel(ZoneDefinition zone) => zone.Level + LevelBonus;
}
