using ArpgBase.Combat.Visuals;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class NovaSpell(SpellToolkit toolkit, ImpactEffects impactEffects) : ISpell
{
    private const float EchoInterval = 0.55f;
    private const float LandingWardSeconds = 3f;
    private const float LandingWaveSeconds = 0.55f;
    private const float WaveSeconds = 0.85f;

    public void Cast(SkillCast cast)
    {
        var profile = cast.Profile;
        var center = profile.Has(SkillTransformation.Targeted)
            ? SpellToolkit.ClampAim(cast)
            : cast.Caster.GlobalPosition;
        ShowWave(center, cast);
        Release(center, cast, SpellToolkit.CreatePower(cast));
        impactEffects.Erupt(center, cast);
        GrantWard(cast);
        if (!profile.Has(SkillTransformation.Echo))
        {
            return;
        }

        var echoCast = cast.FocusOn(SkillTransformation.Echo);
        toolkit.Repeat(
            echoCast.Profile.TransformationCount,
            EchoInterval,
            () => Release(FindEchoCenter(center, cast), cast, SpellToolkit.CreateSecondaryPower(echoCast)));
    }

    private static Vector2 FindEchoCenter(Vector2 center, SkillCast cast)
    {
        return cast.Profile.Has(SkillTransformation.Targeted) ? center : cast.Caster.GlobalPosition;
    }

    private void ShowWave(Vector2 center, SkillCast cast)
    {
        var skill = cast.Profile.Skill;
        toolkit.Effects.ShowWave(new SpellEffectSpec(
            SpellPainters.ForWave(skill),
            center,
            cast.Profile.Radius,
            SpellToolkit.GetPalette(cast),
            skill.Kind == SkillKind.Leap ? LandingWaveSeconds : WaveSeconds,
            cast.Direction.Angle()));
    }

    private void Release(Vector2 center, SkillCast cast, HitPower power)
    {
        var struckEnemies = toolkit.Explode(center, cast.Profile.Radius, cast, power);
        impactEffects.AffectStruck(struckEnemies, cast);
    }

    private static void GrantWard(SkillCast cast)
    {
        if (cast.Profile.WardFraction <= 0f)
        {
            return;
        }

        cast.Caster.Ward(cast.Profile.WardFraction, Math.Max(LandingWardSeconds, cast.Profile.Duration));
    }
}
