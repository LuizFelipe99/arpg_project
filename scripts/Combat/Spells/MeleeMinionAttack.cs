using ArpgBase.Enemies;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class MeleeMinionAttack(SkillCast cast, SpellToolkit toolkit, ImpactEffects impactEffects) : IMinionAttack
{
    public float Reach => cast.Profile.Radius;

    public bool CanReach(Vector2 origin, Enemy target) => true;

    public void Strike(Vector2 origin, Enemy target)
    {
        var struckEnemies = toolkit.StrikeWithin(target.Center, Reach, cast, SpellToolkit.CreatePower(cast));
        impactEffects.AffectStruck(struckEnemies, cast);
    }
}
