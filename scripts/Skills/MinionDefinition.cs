using ArpgBase.Items;

namespace ArpgBase.Skills;

public sealed record MinionDefinition(
    string Id,
    string Name,
    string Description,
    string IconPath,
    string TexturePath,
    string TintHex,
    StatType CountStat,
    bool IsRaisedBySkill,
    float DamageRatio,
    float HealthRatio,
    float AttackPace,
    float AttackRange,
    float BurstRadius,
    float WindupSeconds,
    float FormationRadius,
    float FormationDegrees,
    SkillVisual? MissileVisual = null)
{
    public bool IsRanged => MissileVisual is not null;
}
