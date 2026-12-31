using ArpgBase.Items;

namespace ArpgBase.Players.Powers;

public sealed class ConditionalPower(ItemPowerDefinition definition) : ItemPower(definition)
{
    public override float FindDamageBonus(PowerMoment moment)
    {
        return Definition.Kind switch
        {
            ItemPowerKind.Executioner => moment.TargetLifeRatio <= Definition.Threshold ? Value : 0f,
            ItemPowerKind.FirstStrike => moment.TargetLifeRatio >= Definition.Threshold ? Value : 0f,
            ItemPowerKind.Affliction => moment.IsTargetAfflicted ? Value : 0f,
            ItemPowerKind.LastStand => Value * Math.Clamp(1f - moment.OwnLifeRatio, 0f, 1f),
            ItemPowerKind.Overflow => moment.OwnManaRatio >= Definition.Threshold ? Value : 0f,
            _ => 0f
        };
    }
}
