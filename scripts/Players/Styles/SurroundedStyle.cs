using ArpgBase.Combat;

namespace ArpgBase.Players.Styles;

public sealed class SurroundedStyle(CombatStyleDefinition definition) : CombatStyle(definition)
{
    public override void Advance(StyleMoment moment)
    {
    }

    public override void Observe(StyleSurroundings surroundings) => SetCharge(surroundings.NearbyEnemyCount);

    public override HitPower Sharpen(HitPower power, StrikeTarget target)
    {
        return power with { Multiplier = power.Multiplier * DamageMultiplier };
    }
}
