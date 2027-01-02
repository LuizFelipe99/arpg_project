using ArpgBase.Items;

namespace ArpgBase.Players.Powers;

public sealed class RevengePower(ItemPowerDefinition definition) : TimedPower(definition)
{
    public override void RecordWound() => Activate();
}
