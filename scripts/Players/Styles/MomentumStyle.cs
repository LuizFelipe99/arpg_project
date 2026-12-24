using ArpgBase.Combat;
using ArpgBase.Skills;

namespace ArpgBase.Players.Styles;

public sealed class MomentumStyle(CombatStyleDefinition definition) : CombatStyle(definition)
{
    private float EffectBonus => Charge * Definition.EffectPowerPerCharge;

    public override void Advance(StyleMoment moment)
    {
        if (moment.IsMoving)
        {
            Gain(Definition.GainPerSecond * moment.ElapsedSeconds);
            return;
        }

        base.Advance(moment);
    }

    public override SkillProfile Empower(SkillProfile profile)
    {
        return profile with { EffectBonus = profile.EffectBonus + EffectBonus };
    }

    public override HitPower EmpowerAttack(HitPower power)
    {
        return power with { EffectBonus = power.EffectBonus + EffectBonus };
    }
}
