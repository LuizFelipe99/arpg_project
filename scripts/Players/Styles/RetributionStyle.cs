using ArpgBase.Skills;

namespace ArpgBase.Players.Styles;

public sealed class RetributionStyle(CombatStyleDefinition definition) : CombatStyle(definition)
{
    public override SkillProfile Empower(SkillProfile profile)
    {
        if (profile.Skill.Id != Definition.ReleaseSkillId)
        {
            return profile;
        }

        var releaseMultiplier = 1f + Charge * Definition.ReleaseDamagePerCharge;
        SetCharge(0f);
        return profile with { DamageMultiplier = profile.DamageMultiplier * releaseMultiplier };
    }

    public override void RecordBlock() => Gain(Definition.GainPerBlock);

    public override void RecordWound(float lifePercent) => Gain(lifePercent * Definition.GainPerWoundPercent);
}
