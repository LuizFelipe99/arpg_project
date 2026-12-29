using ArpgBase.Combat;

namespace ArpgBase.Items;

public enum EquipmentSlot
{
    Weapon,
    Shield,
    Helmet,
    Armor,
    Pants,
    Boots,
    Amulet,
    Ring,
    Belt
}

public enum StatType
{
    Damage,
    AttackSpeed,
    CriticalChance,
    MaximumHealth,
    MoveSpeed,
    LifeOnKill,
    ProjectileCount,
    MaximumMana,
    ManaRegeneration,
    Armor,
    BlockChance,
    FireDamage,
    IceDamage,
    LightningDamage,
    DeathDamage,
    PoisonDamage,
    Strength,
    Dexterity,
    Intelligence,
    Energy,
    Vitality,
    SkillDamage,
    CriticalDamage,
    HealthRegeneration,
    PhysicalDamage,
    CastSpeed,
    ClassSpeed,
    LifeOnHit,
    HealthPotionHealing,
    ManaPotionHealing,
    HealthPotionCapacity,
    ManaPotionCapacity,
    DamageBoost,
    CooldownReduction,
    AllSkillLevels,
    FireSkillLevels,
    IceSkillLevels,
    LightningSkillLevels,
    DeathSkillLevels,
    PoisonSkillLevels,
    PhysicalSkillLevels,
    ResistancePenetration,
    MinionSkeletons,
    MinionArchers,
    MinionMages,
    MinionDamage,
    MinionAttackSpeed,
    MinionHealth,
    FireResistance,
    IceResistance,
    LightningResistance,
    DeathResistance,
    PoisonResistance,
    AllResistances
}

public enum LootQuality
{
    Normal,
    Elite,
    Boss
}

public sealed record StatRange(
    StatType Stat,
    float Minimum,
    float Maximum,
    bool ScalesWithLevel,
    int FullPowerLevel = 0);

public sealed record ItemDefinition(
    string Id,
    string Name,
    EquipmentSlot Slot,
    string IconPath,
    StatRange BaseStat,
    Element? Element,
    bool IsTwoHanded,
    string? ClassId,
    UniqueDefinition? Unique = null,
    string? Focus = null,
    BuildDefinition? Build = null,
    string? AffixClassId = null,
    string? BaseItemId = null,
    StatRange? SecondBaseStat = null,
    string? FamilyId = null)
{
    public bool IsUnique => Unique is not null;

    public bool IsExclusive => IsUnique || Build is not null;

    public string OriginalItemId => BaseItemId ?? Id;

    public IReadOnlyList<StatRange> ImplicitStats => SecondBaseStat is null ? [BaseStat] : [BaseStat, SecondBaseStat];

    public int ImplicitCount => SecondBaseStat is null ? 1 : 2;

    public string? AffixSourceClassId => AffixClassId ?? ClassId;

    public Element? FocusElement => Build?.Element ?? (Slot == EquipmentSlot.Weapon ? Element : null);

    public bool HasImplicit(StatType stat) => ImplicitStats.Any(range => range.Stat == stat);

    public bool IsSameTypeAs(ItemDefinition other) => Slot == other.Slot && IsTwoHanded == other.IsTwoHanded;
}

public sealed record RarityDefinition(
    string Id,
    string Name,
    string ColorHex,
    float Weight,
    int AffixCount,
    float PowerMultiplier,
    float SaleValue,
    float StockWeight,
    bool IsSoldInBulk,
    bool IsAlwaysShownOnGround = false,
    int MaximumSockets = 0,
    bool IsUnique = false,
    float MinimumRoll = 0f,
    string? Description = null,
    string? AscendsToId = null,
    int MinimumItemLevel = 0,
    int FullWeightLevel = 0,
    bool IsAnnouncedToEveryone = false)
{
    public float CalculateLevelWeight(int itemLevel)
    {
        if (itemLevel >= FullWeightLevel)
        {
            return Weight;
        }

        var unlockedLevels = Math.Max(0, itemLevel - MinimumItemLevel);
        return Weight * unlockedLevels / (FullWeightLevel - MinimumItemLevel);
    }
}

public sealed record AffixDefinition(
    StatRange Range,
    EquipmentSlot[] Slots,
    float Weight,
    string? ClassId,
    string? MinimumRarityId = null,
    int MinimumItemLevel = 0)
{
    public bool CanRollOn(ItemDefinition definition)
    {
        return Slots.Contains(definition.Slot)
            && (ClassId is null || definition.AffixSourceClassId is null || ClassId == definition.AffixSourceClassId);
    }
}
