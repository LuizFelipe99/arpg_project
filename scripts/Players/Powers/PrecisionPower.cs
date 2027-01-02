using ArpgBase.Items;

namespace ArpgBase.Players.Powers;

public sealed class PrecisionPower(ItemPowerDefinition definition) : ItemPower(definition)
{
    private int _focus;

    public override float Charge => _focus;

    public override float FindCriticalChanceBonus() => Value * _focus;

    public override void RecordHit(bool isCritical)
    {
        _focus = isCritical ? 0 : Math.Min(Definition.MaximumCharge, _focus + 1);
    }
}
