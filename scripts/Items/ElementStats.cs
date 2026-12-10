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

    public static StatType? FindDamageStat(Element element)
    {
        return DamageStats.TryGetValue(element, out var stat) ? stat : null;
    }
}
