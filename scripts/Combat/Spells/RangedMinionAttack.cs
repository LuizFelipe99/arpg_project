using ArpgBase.Enemies;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class RangedMinionAttack(
    SkillCast cast,
    MinionDefinition definition,
    SpellToolkit toolkit,
    ImpactEffects impactEffects) : IMinionAttack
{
    private static readonly Vector2 MuzzleOffset = new(0f, -26f);

    public float Reach => definition.AttackRange;

    public bool CanReach(Vector2 origin, Enemy target) => toolkit.CanReach(origin, target);

    public void Strike(Vector2 origin, Enemy target)
    {
        toolkit.SendBolt(origin + MuzzleOffset, target, cast).Arrived += Land;
    }

    private void Land(Vector2 position, Enemy? target)
    {
        if (!GodotObject.IsInstanceValid(cast.Caster))
        {
            return;
        }

        if (definition.BurstRadius > 0f)
        {
            var struckEnemies = toolkit.Explode(position, definition.BurstRadius, cast, SpellToolkit.CreatePower(cast));
            impactEffects.AffectStruck(struckEnemies, cast);
            return;
        }

        if (target is null)
        {
            return;
        }

        toolkit.DamageDealer.Strike(
            target, cast.Caster, cast.Caster.GlobalPosition.DirectionTo(position), SpellToolkit.CreatePower(cast));
        impactEffects.AffectStruck(target, cast);
    }
}
