using ArpgBase.Combat;

namespace ArpgBase.Players.Styles;

public sealed class SoulHarvestStyle(CombatStyleDefinition definition) : CombatStyle(definition)
{
    public override HitPower Sharpen(HitPower power, StrikeTarget target)
    {
        if (!IsNear(target))
        {
            return power with
            {
                Multiplier = power.Multiplier * DamageMultiplier * (1f - Definition.FarDamagePenalty)
            };
        }

        return power with
        {
            Multiplier = power.Multiplier * DamageMultiplier * (1f + Definition.NearDamageBonus),
            HealingFraction = power.HealingFraction + Definition.NearHealingFraction
        };
    }

    public override void RecordKill(StrikeTarget target)
    {
        if (!IsNear(target))
        {
            return;
        }

        Gain(1f);
    }

    private bool IsNear(StrikeTarget target) => target.Distance <= Definition.Range;
}
