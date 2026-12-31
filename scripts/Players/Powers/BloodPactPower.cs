using ArpgBase.Items;

namespace ArpgBase.Players.Powers;

public sealed class BloodPactPower(ItemPowerDefinition definition) : ItemPower(definition)
{
    public override float LifeCostFraction => Definition.Threshold;

    public override float SkillDamageBonus => Value;
}
