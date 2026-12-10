using ArpgBase.Enemies;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class ChainSpell(SpellToolkit toolkit, SecondaryStrikes secondaryStrikes) : ISpell
{
    private const float CastRange = 560f;
    private const float RepeatInterval = 0.12f;
    private const int ForkWidth = 2;

    public void Cast(SkillCast cast)
    {
        var aimPosition = SpellToolkit.ClampAim(cast);
        var target = toolkit.FindNearest(aimPosition, cast.Profile.Radius)
            .FirstOrDefault(enemy => enemy.Center.DistanceTo(cast.Origin) <= CastRange);
        toolkit.Effects.ShowBolt(cast.Origin, target?.Center ?? aimPosition, SpellToolkit.GetPalette(cast));
        if (target is null)
        {
            return;
        }

        toolkit.DamageDealer.Strike(target, cast.Caster, cast.Direction, SpellToolkit.CreatePower(cast));
        Spread(target, cast);
    }

    private void Spread(Enemy target, SkillCast cast)
    {
        var profile = cast.Profile;
        var power = SpellToolkit.CreatePower(cast);
        switch (profile.Transformation)
        {
            case SkillTransformation.SingleTarget:
                toolkit.Repeat(profile.TransformationCount, RepeatInterval, () => StrikeAgain(target, cast));
                return;
            case SkillTransformation.Fork:
                toolkit.DamageDealer.ChainFrom(target, cast.Caster, new ChainPath(profile.Count - 1, ForkWidth), power);
                return;
        }

        var struckEnemies = toolkit.DamageDealer.ChainFrom(
            target, cast.Caster, new ChainPath(profile.Count - 1), power);
        if (profile.Transformation == SkillTransformation.BurstingTargets)
        {
            secondaryStrikes.BurstAround(struckEnemies, cast);
        }
    }

    private void StrikeAgain(Enemy target, SkillCast cast)
    {
        if (!GodotObject.IsInstanceValid(target) || !target.IsAlive)
        {
            return;
        }

        toolkit.Effects.ShowBolt(cast.Caster.GlobalPosition, target.Center, SpellToolkit.GetPalette(cast));
        toolkit.DamageDealer.Strike(
            target, cast.Caster, cast.Direction, SpellToolkit.CreateSecondaryPower(cast));
    }
}
