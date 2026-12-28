using ArpgBase.Combat;
using ArpgBase.Items;

namespace ArpgBase.Skills;

public enum PassiveEffectKind
{
    ElementDamage,
    EffectPower,
    Combustion,
    Shatter,
    Stat,
    CombustionChance,
    EternalMinions
}

public sealed record PassiveEffect(
    PassiveEffectKind Kind,
    float ValuePerRank,
    Element? Element,
    StatType? Stat,
    float BaseValue = 0f,
    float? MaximumValue = null)
{
    public float CalculateValue(int rank)
    {
        if (rank <= 0)
        {
            return 0f;
        }

        var value = BaseValue + ValuePerRank * rank;
        return MaximumValue is { } maximumValue ? Math.Min(maximumValue, value) : value;
    }
}

public sealed record PassiveDefinition(
    string Id,
    string Name,
    string Description,
    string IconPath,
    IReadOnlyList<PassiveEffect> Effects,
    int MaximumRank = SkillBook.MaximumRank);
