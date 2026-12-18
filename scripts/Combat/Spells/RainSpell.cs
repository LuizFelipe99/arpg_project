using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class RainSpell(SpellToolkit toolkit, SecondaryStrikes secondaryStrikes, ImpactEffects impactEffects)
    : ISpell
{
    private const float SpreadRatio = 2.4f;

    public void Cast(SkillCast cast)
    {
        var aimPosition = SpellToolkit.ClampAim(cast);
        var profile = cast.Profile;
        var rain = new SpellRain();
        rain.Initialize(
            new SpellRainSpec(
                profile.Count,
                profile.Duration,
                profile.Radius,
                SpellToolkit.GetPalette(cast),
                profile.Skill.Visual,
                profile.Skill.Element != Element.Physical),
            () => ChooseTarget(FindCenter(cast, aimPosition), profile.Radius * SpreadRatio),
            position => Land(position, cast));
        toolkit.AddArea(rain);
    }

    private static Vector2 FindCenter(SkillCast cast, Vector2 aimPosition)
    {
        return cast.Profile.Has(SkillTransformation.AroundCaster)
            ? cast.Caster.GlobalPosition
            : aimPosition;
    }

    private void Land(Vector2 position, SkillCast cast)
    {
        var struckEnemies = toolkit.Explode(position, cast.Profile.Radius, cast, SpellToolkit.CreatePower(cast));
        impactEffects.AffectStruck(struckEnemies, cast);
        impactEffects.Erupt(position, cast);
        if (cast.Profile.Has(SkillTransformation.BouncingImpact))
        {
            secondaryStrikes.Bounce(position, cast.FocusOn(SkillTransformation.BouncingImpact));
        }

        if (cast.Profile.Has(SkillTransformation.Split))
        {
            secondaryStrikes.SendFragments(position, cast.FocusOn(SkillTransformation.Split));
        }
    }

    private Vector2 ChooseTarget(Vector2 center, float spread)
    {
        var enemies = toolkit.Horde.FindWithin(center, spread);
        if (enemies.Count > 0)
        {
            return enemies[toolkit.Random.Next(enemies.Count)].Center;
        }

        var distance = spread * Mathf.Sqrt(toolkit.Random.NextSingle());
        return center + Vector2.FromAngle(toolkit.Random.NextSingle() * Mathf.Tau) * distance;
    }
}
