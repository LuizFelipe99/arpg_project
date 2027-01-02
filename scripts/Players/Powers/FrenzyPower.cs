using ArpgBase.Items;

namespace ArpgBase.Players.Powers;

public sealed class FrenzyPower(ItemPowerDefinition definition) : ItemPower(definition)
{
    private int _killCount;
    private float _secondsLeft;

    public override float Charge => _killCount;

    public override float FindDamageBonus(PowerMoment moment) => Value * _killCount;

    public override float RecordKill()
    {
        _killCount = Math.Min(Definition.MaximumCharge, _killCount + 1);
        _secondsLeft = Definition.HoldSeconds;
        return 0f;
    }

    public override void Advance(float elapsedSeconds)
    {
        _secondsLeft = Math.Max(0f, _secondsLeft - elapsedSeconds);
        if (_secondsLeft > 0f)
        {
            return;
        }

        _killCount = 0;
    }
}
