using ArpgBase.Items;

namespace ArpgBase.Players.Powers;

public sealed class CrescendoPower(ItemPowerDefinition definition) : ItemPower(definition)
{
    private int _castCount;

    public override float Charge => _castCount;

    public override float TakeCastBonus()
    {
        if (_castCount < Definition.MaximumCharge)
        {
            _castCount++;
            return 0f;
        }

        _castCount = 0;
        return Value;
    }
}
