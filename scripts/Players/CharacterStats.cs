using ArpgBase.Combat;
using ArpgBase.Items;
using ArpgBase.Skills;

namespace ArpgBase.Players;

public sealed class CharacterStats
{
    private const float BaseArmorForHalfDamage = 100f;
    private const float ArmorForHalfDamagePerLevel = 12f;
    private const float MaximumBlockChance = 0.5f;
    private const float MaximumSkillSpeedBonus = 1f;

    private readonly Dictionary<StatType, float> _itemBonuses;
    private readonly Dictionary<StatType, float> _attributeBonuses;
    private readonly Dictionary<CharacterAttribute, int> _attributeValues;
    private readonly SkillBook _skillBook;
    private readonly IReadOnlyDictionary<StatType, float> _temporaryBonuses;
    private readonly float _armorForHalfDamage;
    private readonly float _baseDamageReduction;

    public CharacterStats(
        CharacterClass characterClass,
        int level,
        IEnumerable<StatRoll> equipmentStats,
        SkillBook skillBook,
        AttributeAllocation allocation,
        IReadOnlyList<AttributeDefinition> attributes,
        IReadOnlyDictionary<StatType, float> temporaryBonuses,
        StatLimits limits)
    {
        _skillBook = skillBook;
        _temporaryBonuses = temporaryBonuses;
        _itemBonuses = equipmentStats
            .GroupBy(roll => roll.Stat)
            .ToDictionary(group => group.Key, group => group.Sum(roll => roll.Value));
        _attributeValues = attributes.ToDictionary(
            attribute => attribute.Attribute,
            attribute => allocation.GetValue(attribute.Attribute) + (int)GetItemBonus(attribute.Stat));
        _attributeBonuses = attributes
            .SelectMany(attribute => attribute.Effects.Select(effect => (
                Stat: characterClass.ResolveStat(effect.Stat),
                Value: effect.ValuePerPoint * _attributeValues[attribute.Attribute])))
            .GroupBy(bonus => bonus.Stat)
            .ToDictionary(group => group.Key, group => group.Sum(bonus => bonus.Value));
        _armorForHalfDamage = BaseArmorForHalfDamage + ArmorForHalfDamagePerLevel * level;
        _baseDamageReduction = characterClass.BaseDamageReduction;

        var gainedLevels = level - 1;
        var primaryPoints = _attributeValues[characterClass.PrimaryAttribute];
        Damage = (characterClass.BaseDamage + characterClass.DamagePerLevel * gainedLevels + GetBonus(StatType.Damage))
            * (1f + characterClass.DamagePerPrimaryPoint * primaryPoints)
            * (1f + GetBonus(StatType.DamageBoost));
        SpeedStat = characterClass.SpeedStat;
        var speedBonus = GetBonus(SpeedStat);
        AttacksPerSecond = characterClass.AttacksPerSecond * (1f + speedBonus);
        SkillSpeedBonus = Math.Min(MaximumSkillSpeedBonus, speedBonus);
        CooldownReduction = Math.Min(limits.MaximumCooldownReduction, GetBonus(StatType.CooldownReduction));
        IsCooldownReductionCapped = GetBonus(StatType.CooldownReduction) >= limits.MaximumCooldownReduction;
        SkillHaste = new SkillHaste(
            Math.Min(MaximumSkillSpeedBonus, GetBonus(StatType.AttackSpeed)),
            Math.Min(MaximumSkillSpeedBonus, GetBonus(StatType.CastSpeed)),
            CooldownReduction,
            limits.MinimumDowntimeSeconds);
        CriticalChance = Math.Min(1f, characterClass.CriticalChance + GetBonus(StatType.CriticalChance));
        CriticalDamageMultiplier = characterClass.CriticalDamage + GetBonus(StatType.CriticalDamage);
        MaximumHealth = characterClass.BaseHealth
            + characterClass.HealthPerLevel * gainedLevels
            + GetBonus(StatType.MaximumHealth);
        MaximumMana = characterClass.BaseMana
            + characterClass.ManaPerLevel * gainedLevels
            + GetBonus(StatType.MaximumMana);
        ManaRegeneration = characterClass.ManaRegeneration + GetBonus(StatType.ManaRegeneration);
        MoveSpeed = characterClass.MoveSpeed * (1f + GetBonus(StatType.MoveSpeed));
        ProjectileCount = characterClass.ProjectileCount + (int)GetBonus(StatType.ProjectileCount);
        LifeOnHit = characterClass.LifeOnHit
            + characterClass.LifeOnHitPerLevel * gainedLevels
            + GetBonus(StatType.LifeOnHit);
    }

    public int GetSkillLevelBonus(Element element)
    {
        var elementBonus = ElementStats.FindSkillLevelStat(element) is { } elementStat ? GetItemBonus(elementStat) : 0f;
        return (int)MathF.Round(GetItemBonus(StatType.AllSkillLevels) + elementBonus);
    }

    public float Damage { get; }
    public StatType SpeedStat { get; }
    public float AttacksPerSecond { get; }
    public float SkillSpeedBonus { get; }
    public float CooldownReduction { get; }
    public bool IsCooldownReductionCapped { get; }
    public SkillHaste SkillHaste { get; }
    public float CriticalChance { get; }
    public float CriticalDamageMultiplier { get; }
    public float MaximumHealth { get; }
    public float MaximumMana { get; }
    public float ManaRegeneration { get; }
    public float MoveSpeed { get; }
    public int ProjectileCount { get; }
    public float LifeOnHit { get; }
    public float SkillDamageBonus => GetBonus(StatType.SkillDamage);
    public float HealthRegeneration => GetBonus(StatType.HealthRegeneration);
    public float LifeOnKill => GetBonus(StatType.LifeOnKill);
    public float Armor => GetBonus(StatType.Armor);
    public float ArmorDamageReduction => Armor / (Armor + _armorForHalfDamage);
    public float DamageReduction => 1f - (1f - _baseDamageReduction) * (1f - ArmorDamageReduction);
    public float BlockChance => Math.Min(MaximumBlockChance, GetBonus(StatType.BlockChance));

    public float GetUncappedResistance(Element element)
    {
        return ElementStats.FindResistanceStat(element) is { } stat
            ? GetBonus(stat) + GetBonus(StatType.AllResistances)
            : 0f;
    }

    public float GetResistance(Element element)
    {
        return Math.Min(DamageFormula.MaximumResistance, GetUncappedResistance(element));
    }

    public float CalculateDamageTaken(float amount, Element element)
    {
        return DamageFormula.ApplyResistance(amount * (1f - DamageReduction), GetResistance(element), 0f);
    }

    public int GetAttributeValue(CharacterAttribute attribute) => _attributeValues[attribute];

    public float GetItemBonus(StatType stat) => _itemBonuses.GetValueOrDefault(stat);

    public float GetBonus(StatType stat) => GetItemBonus(stat)
        + _attributeBonuses.GetValueOrDefault(stat)
        + _skillBook.GetStatBonus(stat)
        + _temporaryBonuses.GetValueOrDefault(stat);

    public float GetEffectBonus(Element element)
    {
        return _skillBook.GetPassiveBonus(PassiveEffectKind.EffectPower, element);
    }

    public float GetElementBonus(Element element)
    {
        return ElementStats.FindDamageStat(element) is { } damageStat
            ? GetItemBonus(damageStat) + _skillBook.GetPassiveBonus(PassiveEffectKind.ElementDamage, element)
            : 0f;
    }
}
