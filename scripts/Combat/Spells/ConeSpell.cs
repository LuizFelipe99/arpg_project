using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class ConeSpell(SpellToolkit toolkit, SecondaryStrikes secondaryStrikes) : ISpell
{
    private const float HalfAngleRadians = 0.55f;
    private const float FocusedHalfAngleRadians = 0.13f;

    public void Cast(SkillCast cast)
    {
        var shape = new ConeShape(cast.Origin, cast.Direction, cast.Profile.Radius, FindHalfAngle(cast.Profile));
        var struckEnemies = toolkit.Horde.FindWithin(shape.Origin, shape.Range)
            .Where(enemy => shape.Contains(enemy))
            .ToList();
        ShowBreath(shape, cast);
        foreach (var enemy in struckEnemies)
        {
            var direction = shape.Origin.DirectionTo(enemy.Center);
            toolkit.DamageDealer.Strike(enemy, cast.Caster, direction, SpellToolkit.CreatePower(cast));
        }

        if (cast.Profile.Transformation == SkillTransformation.BurstingTargets)
        {
            secondaryStrikes.BurstAround(struckEnemies, cast);
        }
    }

    private static float FindHalfAngle(SkillProfile profile)
    {
        return profile.Transformation switch
        {
            SkillTransformation.Focused => FocusedHalfAngleRadians,
            SkillTransformation.FullCircle => Mathf.Pi,
            _ => HalfAngleRadians
        };
    }

    private void ShowBreath(ConeShape shape, SkillCast cast)
    {
        var palette = SpellToolkit.GetPalette(cast);
        if (cast.Profile.Skill.Element == Element.Physical)
        {
            toolkit.Effects.ShowSlash(shape, palette);
            return;
        }

        if (cast.Profile.Transformation != SkillTransformation.FullCircle)
        {
            toolkit.Effects.ShowCone(shape, palette);
            return;
        }

        toolkit.Effects.ShowExplosion(shape.Origin, shape.Range, palette);
        toolkit.Effects.EmitBurst(shape.Origin, palette.Main, 40, shape.Range * 4f);
    }
}
