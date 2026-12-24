using ArpgBase.Combat;
using ArpgBase.Skills;

namespace ArpgBase.Players.Styles;

public sealed class AimStyle(CombatStyleDefinition definition) : CombatStyle(definition)
{
    public override void Advance(StyleMoment moment)
    {
        if (!moment.IsMoving)
        {
            Gain(Definition.GainPerSecond * moment.ElapsedSeconds);
            return;
        }

        base.Advance(moment);
    }

    public override SkillProfile Empower(SkillProfile profile)
    {
        if (!profile.Skill.HasTag(SkillTag.Arrow))
        {
            return profile;
        }

        if (profile.Skill.IsQuick)
        {
            return profile with { DamageMultiplier = profile.DamageMultiplier * DamageMultiplier };
        }

        var releaseMultiplier = 1f + Charge * Definition.ReleaseDamagePerCharge;
        SetCharge(0f);
        return profile with { DamageMultiplier = profile.DamageMultiplier * releaseMultiplier };
    }

    public override HitPower EmpowerAttack(HitPower power)
    {
        return power with { Multiplier = power.Multiplier * DamageMultiplier };
    }
}
