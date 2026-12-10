using ArpgBase.Combat;
using ArpgBase.Items;

namespace ArpgBase.Skills;

public enum PassiveEffectKind
{
    ElementDamage,
    EffectPower,
    Combustion,
    Shatter,
    Stat
}

public sealed record PassiveEffect(
    PassiveEffectKind Kind,
    float ValuePerRank,
    Element? Element,
    StatType? Stat);

public sealed record PassiveDefinition(
    string Id,
    string Name,
    string Description,
    string IconPath,
    IReadOnlyList<PassiveEffect> Effects);
