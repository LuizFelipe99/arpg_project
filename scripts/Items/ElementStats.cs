using ArpgBase.Combat;

namespace ArpgBase.Items;

public static class ElementStats
{
    private static readonly Dictionary<Element, StatType> DamageStats = new()
    {
        [Element.Fire] = StatType.FireDamage,
        [Element.Ice] = StatType.IceDamage,
        [Element.Lightning] = StatType.LightningDamage,
        [Element.Death] = StatType.DeathDamage,
        [Element.Poison] = StatType.PoisonDamage,
        [Element.Physical] = StatType.PhysicalDamage
    };

    private static readonly Dictionary<Element, StatType> SkillLevelStats = new()
    {
        [Element.Fire] = StatType.FireSkillLevels,
        [Element.Ice] = StatType.IceSkillLevels,
        [Element.Lightning] = StatType.LightningSkillLevels,
        [Element.Death] = StatType.DeathSkillLevels,
        [Element.Poison] = StatType.PoisonSkillLevels,
        [Element.Physical] = StatType.PhysicalSkillLevels
    };

    private static readonly Dictionary<Element, StatType> ResistanceStats = new()
    {
        [Element.Fire] = StatType.FireResistance,
        [Element.Ice] = StatType.IceResistance,
        [Element.Lightning] = StatType.LightningResistance,
        [Element.Death] = StatType.DeathResistance,
        [Element.Poison] = StatType.PoisonResistance
    };

    public static IEnumerable<Element> ResistibleElements => ResistanceStats.Keys;

    public static StatType? FindResistanceStat(Element element)
    {
        return ResistanceStats.TryGetValue(element, out var stat) ? stat : null;
    }

    public static StatType? FindSkillLevelStat(Element element)
    {
        return SkillLevelStats.TryGetValue(element, out var stat) ? stat : null;
    }

    public static Element? FindElement(StatType stat)
    {
        return DamageStats
            .Concat(SkillLevelStats)
            .Where(entry => entry.Value == stat)
            .Select(entry => (Element?)entry.Key)
            .FirstOrDefault();
    }

    public static StatType? FindDamageStat(Element element)
    {
        return DamageStats.TryGetValue(element, out var stat) ? stat : null;
    }
}
