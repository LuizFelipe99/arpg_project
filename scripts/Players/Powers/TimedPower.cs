using ArpgBase.Items;

namespace ArpgBase.Players.Powers;

public abstract class TimedPower(ItemPowerDefinition definition) : ItemPower(definition)
{
    private float _secondsLeft;

    public override float Charge => _secondsLeft;
    public override float MaximumCharge => Definition.HoldSeconds;

    public override float FindDamageBonus(PowerMoment moment) => _secondsLeft > 0f ? Value : 0f;

    public override void Advance(float elapsedSeconds)
    {
        _secondsLeft = Math.Max(0f, _secondsLeft - elapsedSeconds);
    }

    protected void Activate()
    {
        _secondsLeft = Definition.HoldSeconds;
    }
}
