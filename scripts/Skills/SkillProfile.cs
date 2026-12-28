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
    IReadOnlyList<ActiveTransformation> Transformations,
    int TransformationCount,
    float TransformationPower)
{
    private const float MinimumCostRatio = 0.3f;
    private const float ManaCostGrowthPerRank = 0.03f;
    private const float ColossalRadiusRatio = 1.9f;
    private const int SustainPulsesPerRenewal = 4;

    public IReadOnlyList<MinionSquad> Squads { get; init; } = [];

    public bool HasEternalMinions { get; init; }

    public float WardFraction => Skill.WardFraction + FindPower(SkillTransformation.Ward);

    public bool IsSustained => Has(SkillTransformation.Perpetual);

    public float SustainManaPerSecond => IsSustained ? ManaCost / Duration : 0f;

    public int PulseCount => Skill.PulseInterval > 0f ? (int)MathF.Round(Duration / Skill.PulseInterval) : 0;

    public static SkillProfile Create(
        SkillDefinition skill,
        int rank,
        IReadOnlyDictionary<SkillModifier, float> modifiers,
        IReadOnlyList<ActiveTransformation> transformations,
        SkillHaste haste)
    {
        var duration = skill.Duration * Scale(SkillModifier.Duration);
        var profile = new SkillProfile(
            skill,
            (skill.DamageMultiplier + skill.DamagePerRank * (rank - 1)) * Scale(SkillModifier.Damage),
            Read(SkillModifier.CriticalChance),
            Read(SkillModifier.CriticalDamage),
            skill.Radius * Scale(SkillModifier.Radius),
            CalculateCooldown(
                skill, skill.Cooldown * Math.Max(MinimumCostRatio, Scale(SkillModifier.Cooldown)), duration, haste),
            skill.ManaCost
                * (1f + ManaCostGrowthPerRank * (rank - 1))
                * Math.Max(MinimumCostRatio, Scale(SkillModifier.ManaCost)),
            skill.Count + (int)Read(SkillModifier.Count),
            duration,
            Read(SkillModifier.EffectPower),
            skill.FreezeSeconds + Read(SkillModifier.FreezeSeconds),
            Read(SkillModifier.Healing),
            Read(SkillModifier.Execution),
            skill.FinalBlast + Read(SkillModifier.FinalBlast),
            transformations,
            0,
            0f);
        return transformations.Aggregate(profile, (reshaped, transformation) => reshaped.Reshape(transformation));

        float Read(SkillModifier modifier) => modifiers.GetValueOrDefault(modifier);

        float Scale(SkillModifier modifier) => 1f + Read(modifier);
    }

    private static float CalculateCooldown(SkillDefinition skill, float baseCooldown, float duration, SkillHaste haste)
    {
        var hastedCooldown = baseCooldown / (1f + haste.FindSpeedBonus(skill));
        if (skill.IsQuick)
        {
            return hastedCooldown;
        }

        var reducedCooldown = hastedCooldown * (1f - haste.CooldownReduction);
        if (duration <= 0f)
        {
            return reducedCooldown;
        }

        var shortestCooldown = Math.Min(hastedCooldown, duration + haste.MinimumDowntimeSeconds);
        return Math.Max(reducedCooldown, shortestCooldown);
    }

    public bool Has(SkillTransformation kind) => FindActive(kind) is not null;

    public float FindPower(SkillTransformation kind) => FindActive(kind)?.Power ?? 0f;

    public int FindCount(SkillTransformation kind) => FindActive(kind)?.Count ?? 0;

    public SkillProfile FocusOn(SkillTransformation kind)
    {
        return FindActive(kind) is { } transformation
            ? this with { TransformationCount = transformation.Count, TransformationPower = transformation.Power }
            : this with { TransformationCount = 0, TransformationPower = 0f };
    }

    private ActiveTransformation? FindActive(SkillTransformation kind)
    {
        for (var transformationIndex = 0; transformationIndex < Transformations.Count; transformationIndex++)
        {
            if (Transformations[transformationIndex].Kind == kind)
            {
                return Transformations[transformationIndex];
            }
        }

        return null;
    }

    private SkillProfile Reshape(ActiveTransformation transformation)
    {
        return transformation.Kind switch
        {
            SkillTransformation.Colossal => this with
            {
                Count = 1,
                Duration = 0f,
                DamageMultiplier = DamageMultiplier * Count * transformation.Power,
                Radius = Radius * ColossalRadiusRatio
            },
            SkillTransformation.Fork => this with { Count = Count + transformation.Count },
            SkillTransformation.Perpetual => Sustain(transformation.Power),
            _ => this
        };
    }

    private SkillProfile Sustain(float bonusRatio)
    {
        var renewalSeconds = Skill.PulseInterval * SustainPulsesPerRenewal;
        var manaScale = Skill.ManaCost > 0f ? ManaCost / Skill.ManaCost : 1f;
        return this with
        {
            Duration = renewalSeconds,
            Cooldown = renewalSeconds,
            ManaCost = Skill.SustainManaPerSecond * manaScale * renewalSeconds,
            DamageMultiplier = DamageMultiplier * (Skill.SustainDamageRatio + bonusRatio)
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
            ExecutionThreshold = ExecutionThreshold,
            ArmorDamageRatio = Skill.ArmorDamageRatio,
            ResourceGain = Skill.ResourceGain,
            TauntSeconds = Skill.TauntSeconds
        };
    }
}
