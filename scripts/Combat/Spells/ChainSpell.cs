using ArpgBase.Enemies;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class ChainSpell(SpellToolkit toolkit, ImpactEffects impactEffects) : ISpell
{
    private const float AimTolerance = 40f;
    private const float RepeatInterval = 0.12f;
    private const int ForkWidth = 2;

    public void Cast(SkillCast cast)
    {
        var aimPosition = SpellToolkit.ClampAim(cast);
        var reach = SpellToolkit.FindCastRange(cast) + AimTolerance;
        var target = toolkit.FindNearest(aimPosition, cast.Profile.Radius)
            .FirstOrDefault(enemy => enemy.Center.DistanceTo(cast.Origin) <= reach);
        ShowLink(cast.Origin, target?.Center ?? aimPosition, cast);
        if (target is null)
        {
            return;
        }

        toolkit.DamageDealer.Strike(target, cast.Caster, cast.Direction, SpellToolkit.CreatePower(cast));
        Spread(target, cast);
    }

    private void Spread(Enemy target, SkillCast cast)
    {
        impactEffects.Erupt(target.Center, cast);
        if (cast.Profile.Has(SkillTransformation.SingleTarget))
        {
            impactEffects.AffectStruck(target, cast);
            var focusedCast = cast.FocusOn(SkillTransformation.SingleTarget);
            toolkit.Repeat(
                focusedCast.Profile.TransformationCount, RepeatInterval, () => StrikeAgain(target, focusedCast));
            return;
        }

        var width = cast.Profile.Has(SkillTransformation.Fork) ? ForkWidth : 1;
        var struckEnemies = toolkit.DamageDealer.ChainFrom(
            target, cast.Caster, new ChainPath(cast.Profile.Count - 1, width, cast.Profile.Skill.Visual), SpellToolkit.CreatePower(cast));
        impactEffects.AffectStruck(struckEnemies, cast);
    }

    private void ShowLink(Vector2 origin, Vector2 destination, SkillCast cast)
    {
        var skill = cast.Profile.Skill;
        toolkit.Effects.ShowLink(origin, destination, SpellToolkit.GetPalette(cast), skill.Visual, skill.Element);
    }

    private void StrikeAgain(Enemy target, SkillCast cast)
    {
        if (!GodotObject.IsInstanceValid(target) || !target.IsAlive)
        {
            return;
        }

        ShowLink(cast.Caster.GlobalPosition, target.Center, cast);
        toolkit.DamageDealer.Strike(
            target, cast.Caster, cast.Direction, SpellToolkit.CreateSecondaryPower(cast));
    }
}
