using ArpgBase.Items;

namespace ArpgBase.Players.Powers;

public sealed class AcrobatPower(ItemPowerDefinition definition) : TimedPower(definition)
{
    public override void RecordDash() => Activate();
}
