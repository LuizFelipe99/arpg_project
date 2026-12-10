using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class LeapSpell(ISpell landingSpell) : ISpell
{
    private const float LeapRange = 280f;

    public void Cast(SkillCast cast)
    {
        var offset = (cast.AimPosition - cast.Caster.GlobalPosition).LimitLength(LeapRange);
        cast.Caster.Leap(offset, cast.Profile.Skill.ProjectileSpeed, () => landingSpell.Cast(cast));
    }
}
