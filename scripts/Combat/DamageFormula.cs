using ArpgBase.Players;

namespace ArpgBase.Combat;

public static class DamageFormula
{
    public const float MinimumVariation = 0.85f;
    public const float MaximumVariation = 1.15f;

    public static float CalculateBase(CharacterStats stats, HitPower power)
    {
        var damage = stats.Damage + stats.Armor * power.ArmorDamageRatio;
        return damage * (1f + stats.GetElementBonus(power.Element)) * power.Multiplier;
    }

    public const float MaximumResistance = 0.75f;

    public static float ApplyResistance(float damage, float resistance, float penetration)
    {
        var effectiveResistance = resistance > 0f ? Math.Max(0f, resistance - penetration) : resistance;
        return damage * (1f - Math.Min(MaximumResistance, effectiveResistance));
    }

    public static float CalculateCriticalChance(CharacterStats stats, HitPower power)
    {
        return Math.Min(1f, stats.CriticalChance + power.CriticalChanceBonus);
    }

    public static float CalculateCriticalMultiplier(CharacterStats stats, HitPower power)
    {
        return stats.CriticalDamageMultiplier + power.CriticalDamageBonus;
    }

    public static float CalculateAverage(CharacterStats stats, HitPower power)
    {
        var criticalGain = CalculateCriticalMultiplier(stats, power) - 1f;
        return CalculateBase(stats, power) * (1f + CalculateCriticalChance(stats, power) * criticalGain);
    }

    public static float CalculateEffectPower(Character character, ElementDefinition element, float effectBonus)
    {
        return element.EffectPower * (1f + character.Stats.GetEffectBonus(element.Element) + effectBonus);
    }
}
