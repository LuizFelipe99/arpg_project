namespace ArpgBase.World;

public sealed record ProgressionStep(int MinimumLevel, float HealthMultiplier, float DamageMultiplier);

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
    float MonsterSpeedMultiplier = 1f,
    IReadOnlyList<ProgressionStep>? ProgressionSteps = null)
{
    private const int MaximumMonsterLevel = 100;

    public static readonly ProgressionStep InitialStep = new(0, 1f, 1f);

    public ProgressionStep FindProgressionStep(int level)
    {
        return ProgressionSteps?.LastOrDefault(step => level >= step.MinimumLevel) ?? InitialStep;
    }

    public int GetLevel(ZoneDefinition zone) => Math.Min(MaximumMonsterLevel, zone.Level + LevelBonus);
}
