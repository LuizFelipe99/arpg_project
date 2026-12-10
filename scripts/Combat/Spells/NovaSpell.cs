using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class NovaSpell(SpellToolkit toolkit, SecondaryStrikes secondaryStrikes) : ISpell
{
    private const float EchoInterval = 0.55f;
    private const float LandingWardSeconds = 3f;

    public void Cast(SkillCast cast)
    {
        var profile = cast.Profile;
        var center = profile.Transformation == SkillTransformation.Targeted
            ? SpellToolkit.ClampAim(cast)
            : cast.Caster.GlobalPosition;
        toolkit.Explode(center, profile.Radius, cast, SpellToolkit.CreatePower(cast));
        GrantWard(cast);
        switch (profile.Transformation)
        {
            case SkillTransformation.Slowing:
                toolkit.SlowWithin(center, cast);
                return;
            case SkillTransformation.Echo:
                toolkit.Repeat(profile.TransformationCount, EchoInterval, () => ReleaseEcho(cast));
                return;
            case SkillTransformation.RadialShards:
                secondaryStrikes.LaunchShards(new ShardBurst(cast.Origin, cast.Direction, Mathf.Tau, null), cast);
                return;
        }
    }

    private static void GrantWard(SkillCast cast)
    {
        if (cast.Profile.WardFraction <= 0f)
        {
            return;
        }

        cast.Caster.Ward(cast.Profile.WardFraction, Math.Max(LandingWardSeconds, cast.Profile.Duration));
    }

    private void ReleaseEcho(SkillCast cast)
    {
        toolkit.Explode(
            cast.Caster.GlobalPosition, cast.Profile.Radius, cast, SpellToolkit.CreateSecondaryPower(cast));
    }
}
