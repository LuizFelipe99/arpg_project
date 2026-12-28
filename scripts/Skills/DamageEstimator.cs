using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Players;

namespace ArpgBase.Skills;

public sealed record DamageEstimate(
    float MinimumHit,
    float MaximumHit,
    float CriticalMultiplier,
    float CriticalChance,
    int HitCount,
    float DamagePerSecond,
    float MaximumDamagePerSecond,
    float PeriodicDamagePerSecond);

public sealed class DamageEstimator(GameCatalog catalog, Character character)
{
    public DamageEstimate EstimateAttack()
    {
        var stats = character.Stats;
        var power = new HitPower(character.AttackElement, 1f);
        return Estimate(power, new AttackRhythm(1, stats.ProjectileCount, 1f / stats.AttacksPerSecond, 0f, 0f));
    }

    public DamageEstimate EstimateSkill(SkillProfile profile)
    {
        var hitCount = CountGuaranteedHits(profile);
        var rhythm = new AttackRhythm(
            hitCount,
            hitCount,
            CalculateInterval(profile),
            profile.Skill.Kind == SkillKind.Shout ? 0f : profile.Duration,
            profile.FinalBlast + CountExtraHits(profile) + CountMinionStrengthGap(profile));
        return Estimate(profile.CreateHitPower(character.Stats.SkillDamageBonus), rhythm);
    }

    private static float CalculateInterval(SkillProfile profile)
    {
        return profile.Skill.Kind == SkillKind.Summon
            ? Math.Max(profile.Cooldown, profile.Duration)
            : profile.Cooldown;
    }

    private static int CountGuaranteedHits(SkillProfile profile)
    {
        return profile.Skill.Kind switch
        {
            SkillKind.Ground or SkillKind.Aura or SkillKind.Orb => profile.PulseCount,
            SkillKind.Rain => profile.Count,
            SkillKind.Summon => profile.Squads.Sum(squad => CountSquadHits(profile, squad)),
            SkillKind.Flicker => 1 + profile.FindCount(SkillTransformation.ChainingTargets),
            _ => 1
        };
    }

    private static int CountSquadHits(SkillProfile profile, MinionSquad squad)
    {
        return (int)MathF.Round(profile.PulseCount * squad.Count * squad.Pace);
    }

    private static float CountMinionStrengthGap(SkillProfile profile)
    {
        return profile.Squads.Sum(squad => CountSquadHits(profile, squad) * (squad.Definition.DamageRatio - 1f));
    }

    private static float CountExtraHits(SkillProfile profile)
    {
        return profile.Transformations.Sum(transformation => CountExtraHits(profile, transformation));
    }

    private static float CountExtraHits(SkillProfile profile, ActiveTransformation transformation)
    {
        return transformation.Power * transformation.Kind switch
        {
            SkillTransformation.SingleTarget or SkillTransformation.Echo => transformation.Count,
            SkillTransformation.ScorchedGround => transformation.Count * CountGuaranteedHits(profile),
            SkillTransformation.HuntingSparks => profile.PulseCount,
            SkillTransformation.Cluster
                or SkillTransformation.Returning
                or SkillTransformation.RadialShards => 1f,
            SkillTransformation.Exploding => profile.Squads.Sum(squad => squad.Count * squad.Definition.DamageRatio),
            _ => 0f
        };
    }

    private DamageEstimate Estimate(HitPower power, AttackRhythm rhythm)
    {
        var stats = character.Stats;
        var baseDamage = DamageFormula.CalculateBase(stats, power);
        var averageHit = DamageFormula.CalculateAverage(stats, power);
        var periodicDamage = EstimatePeriodicDamage(power, averageHit, rhythm);
        return new DamageEstimate(
            baseDamage * DamageFormula.MinimumVariation,
            baseDamage * DamageFormula.MaximumVariation,
            DamageFormula.CalculateCriticalMultiplier(stats, power),
            DamageFormula.CalculateCriticalChance(stats, power),
            rhythm.GuaranteedHits,
            averageHit * (rhythm.GuaranteedHits + rhythm.ExtraHits) / rhythm.Interval + periodicDamage,
            averageHit * (rhythm.PossibleHits + rhythm.ExtraHits) / rhythm.Interval + periodicDamage,
            periodicDamage);
    }

    private float EstimatePeriodicDamage(HitPower power, float averageHit, AttackRhythm rhythm)
    {
        var effectPower = DamageFormula.CalculateEffectPower(
            character, catalog.GetElement(power.Element), power.EffectBonus);
        return power.Element switch
        {
            Element.Fire or Element.Physical =>
                averageHit * effectPower * CalculateUptime(StatusEffects.WoundSeconds, rhythm),
            Element.Poison => averageHit * effectPower * StatusEffects.MaximumPoisonStacks,
            _ => 0f
        };
    }

    private static float CalculateUptime(float effectSeconds, AttackRhythm rhythm)
    {
        return Math.Min(1f, (rhythm.ActiveSeconds + effectSeconds) / rhythm.Interval);
    }

    private readonly record struct AttackRhythm(
        int GuaranteedHits,
        int PossibleHits,
        float Interval,
        float ActiveSeconds,
        float ExtraHits);
}
