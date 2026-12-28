using ArpgBase.Combat;
using ArpgBase.Items;

namespace ArpgBase.Players;

public enum CharacterAttribute
{
    Strength,
    Dexterity,
    Intelligence,
    Energy,
    Vitality
}

public sealed record AttributeEffect(StatType Stat, float ValuePerPoint);

public sealed record AttributeDefinition(
    CharacterAttribute Attribute,
    StatType Stat,
    string Name,
    string Description,
    IReadOnlyList<AttributeEffect> Effects);

public sealed record CharacterClass(
    string Id,
    string Name,
    string Description,
    CharacterAttribute PrimaryAttribute,
    float DamagePerPrimaryPoint,
    IReadOnlyDictionary<CharacterAttribute, int> StartingAttributes,
    float BaseDamage,
    float DamagePerLevel,
    float AttacksPerSecond,
    float CriticalChance,
    float CriticalDamage,
    float BaseHealth,
    float HealthPerLevel,
    float BaseMana,
    float ManaPerLevel,
    float ManaRegeneration,
    float MoveSpeed,
    int ProjectileCount,
    Element DefaultElement,
    float AttackRange,
    string StartingItemId,
    string TitleSkinId,
    StatType SpeedStat = StatType.AttackSpeed,
    float BaseDamageReduction = 0f,
    float LifeOnHit = 0f,
    float LifeOnHitPerLevel = 0f,
    float SkillDamageScale = 1f,
    string FamilyId = "",
    string? StartingShieldId = null,
    ProjectileLook ProjectileLook = ProjectileLook.Orb,
    string? AffixClassId = null,
    bool CommandsMinions = false)
{
    public string LootClassId => AffixClassId ?? Id;

    public bool IsMelee => AttackRange > 0f;

    public StatType ResolveStat(StatType stat) => stat == StatType.ClassSpeed ? SpeedStat : stat;

    public bool BenefitsFrom(StatType stat)
    {
        if (MinionStats.Includes(stat))
        {
            return CommandsMinions;
        }

        return stat is not (StatType.AttackSpeed or StatType.CastSpeed) || stat == SpeedStat;
    }
}
