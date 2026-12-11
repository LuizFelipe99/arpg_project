using ArpgBase.Combat;

namespace ArpgBase.Skills;

public sealed record SkillProfile(
    SkillDefinition Skill,
    float DamageMultiplier,
    float CriticalChanceBonus,
    float CriticalDamageBonus,
    float Radius,
    float Cooldown,
    float ManaCost,
    int Count,
    float Duration,
    float EffectBonus,
    float FreezeSeconds,
    float HealingFraction,
    float ExecutionThreshold,
    float FinalBlast,
    SkillTransformation? Transformation,
    int TransformationCount,
    float TransformationPower)
{
    private const float MinimumCostRatio = 0.3f;
    private const float ManaCostGrowthPerRank = 0.03f;
    private const float ColossalRadiusRatio = 1.9f;

    public float WardFraction => Skill.WardFraction
        + (Transformation == SkillTransformation.Ward ? TransformationPower : 0f);

    public int PulseCount => Skill.PulseInterval > 0f ? (int)MathF.Round(Duration / Skill.PulseInterval) : 0;

    public static SkillProfile Create(
        SkillDefinition skill,
        int rank,
        IReadOnlyDictionary<SkillModifier, float> modifiers,
        SkillTransformation? transformation,
        float speedBonus)
    {
        var profile = new SkillProfile(
            skill,
            (skill.DamageMultiplier + skill.DamagePerRank * (rank - 1)) * Scale(SkillModifier.Damage),
            Read(SkillModifier.CriticalChance),
            Read(SkillModifier.CriticalDamage),
            skill.Radius * Scale(SkillModifier.Radius),
            skill.Cooldown
                * Math.Max(MinimumCostRatio, Scale(SkillModifier.Cooldown))
                / CalculateSpeedDivisor(skill, speedBonus),
            skill.ManaCost
                * (1f + ManaCostGrowthPerRank * (rank - 1))
                * Math.Max(MinimumCostRatio, Scale(SkillModifier.ManaCost)),
            skill.Count + (int)Read(SkillModifier.Count),
            skill.Duration * Scale(SkillModifier.Duration),
            Read(SkillModifier.EffectPower),
            skill.FreezeSeconds + Read(SkillModifier.FreezeSeconds),
            Read(SkillModifier.Healing),
            Read(SkillModifier.Execution),
            skill.FinalBlast + Read(SkillModifier.FinalBlast),
            transformation,
            (int)Read(SkillModifier.TransformationCount),
            Read(SkillModifier.TransformationPower));
        return profile.Reshape();

        float Read(SkillModifier modifier) => modifiers.GetValueOrDefault(modifier);

        float Scale(SkillModifier modifier) => 1f + Read(modifier);
    }

    private static float CalculateSpeedDivisor(SkillDefinition skill, float speedBonus)
    {
        return skill.IsQuick ? 1f + speedBonus : 1f;
    }

    private SkillProfile Reshape()
    {
        return Transformation switch
        {
            SkillTransformation.Colossal => this with
            {
                Count = 1,
                Duration = 0f,
                DamageMultiplier = DamageMultiplier * Count * TransformationPower,
                Radius = Radius * ColossalRadiusRatio
            },
            SkillTransformation.Fork => this with { Count = Count + TransformationCount },
            _ => this
        };
    }

    public HitPower CreateHitPower(float skillDamageBonus)
    {
        return new HitPower(Skill.Element, DamageMultiplier * (1f + skillDamageBonus))
        {
            CriticalChanceBonus = CriticalChanceBonus,
            CriticalDamageBonus = CriticalDamageBonus,
            EffectBonus = EffectBonus,
            FreezeSeconds = FreezeSeconds,
            HealingFraction = HealingFraction,
            ExecutionThreshold = ExecutionThreshold
        };
    }
}
