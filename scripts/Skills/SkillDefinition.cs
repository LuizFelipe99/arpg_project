using ArpgBase.Combat;

namespace ArpgBase.Skills;

public enum SkillKind
{
    ExplosiveProjectile,
    PiercingProjectile,
    Chain,
    Nova,
    Cone,
    Smite,
    Rain,
    Ground,
    Aura,
    Orb,
    Leap,
    Shout,
    Flicker,
    Summon
}

public enum SkillPace
{
    Quick,
    Powerful
}

public sealed record SkillDefinition(
    string Id,
    string Name,
    string Description,
    Element Element,
    string IconPath,
    SkillKind Kind,
    float ManaCost,
    float Cooldown,
    float DamageMultiplier,
    float DamagePerRank,
    float Radius,
    int Count = 1,
    float Duration = 0f,
    float PulseInterval = 0f,
    float ProjectileSpeed = 0f,
    float ProjectileLifetime = 0f,
    float ProjectileScale = 1f,
    float FreezeSeconds = 0f,
    float FinalBlast = 0f,
    float WardFraction = 0f,
    SkillPace Pace = SkillPace.Powerful,
    float SustainManaPerSecond = 0f,
    float SustainDamageRatio = 1f,
    float ArmorDamageRatio = 0f,
    IReadOnlyList<SkillTag>? Tags = null,
    SkillVisual Visual = SkillVisual.Default,
    float ResourceCost = 0f,
    float ResourceGain = 0f,
    float ResourceOnCast = 0f,
    bool ConsumesResource = false,
    float DamagePerResourceSpent = 0f,
    float TargetRange = 0f,
    FlickerTuning? Flicker = null,
    float TauntSeconds = 0f,
    bool IsCenteredOnCaster = false,
    float MinionHealthRatio = 0f)
{
    public bool IsQuick => Pace == SkillPace.Quick;

    public bool UsesAttackSpeed => HasTag(SkillTag.Attack);

    public bool HasTag(SkillTag tag) => Tags?.Contains(tag) == true;
}
