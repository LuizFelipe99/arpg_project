using ArpgBase.Combat;
using ArpgBase.Items;

namespace ArpgBase.Skills;

public readonly record struct PassiveEffectQuery(PassiveEffectKind? Kind, Element? Element, StatType? Stat)
{
    public static PassiveEffectQuery ForKind(PassiveEffectKind kind, Element? element) => new(kind, element, null);

    public static PassiveEffectQuery ForStat(StatType stat) => new(null, null, stat);

    public bool Matches(PassiveEffect effect)
    {
        return Stat is { } stat ? effect.Stat == stat : effect.Kind == Kind && effect.Element == Element;
    }
}
