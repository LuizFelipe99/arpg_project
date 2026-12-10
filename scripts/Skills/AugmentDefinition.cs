namespace ArpgBase.Skills;

public enum SkillModifier
{
    Damage,
    CriticalChance,
    CriticalDamage,
    Radius,
    Cooldown,
    ManaCost,
    Count,
    Duration,
    EffectPower,
    FreezeSeconds,
    Healing,
    Execution,
    FinalBlast,
    TransformationCount,
    TransformationPower
}

public sealed record AugmentEffect(SkillModifier Modifier, float ValuePerRank);

public sealed record AugmentDefinition(
    string Id,
    string SkillId,
    string Name,
    int Branch,
    int Tier,
    int Lane,
    string IconPath,
    IReadOnlyList<AugmentEffect> Effects,
    SkillTransformation? Transformation = null,
    string Description = "");
