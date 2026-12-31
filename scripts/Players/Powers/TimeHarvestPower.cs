using ArpgBase.Items;

namespace ArpgBase.Players.Powers;

public sealed class TimeHarvestPower(ItemPowerDefinition definition) : ItemPower(definition)
{
    private float _secondsUntilReady;

    public override float RecordKill()
    {
        if (_secondsUntilReady > 0f)
        {
            return 0f;
        }

        _secondsUntilReady = Definition.HoldSeconds;
        return Value;
    }

    public override void Advance(float elapsedSeconds)
    {
        _secondsUntilReady = Math.Max(0f, _secondsUntilReady - elapsedSeconds);
    }
}
