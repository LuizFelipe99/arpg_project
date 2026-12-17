using ArpgBase.Skills;

namespace ArpgBase.Players;

public sealed class ResourcePool(ResourceDefinition definition)
{
    private float _secondsSinceGain = float.MaxValue;

    public ResourceDefinition Definition => definition;
    public float Current { get; private set; }
    public float Fraction => Current / definition.Maximum;

    public void Gain(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        Current = Math.Min(definition.Maximum, Current + amount);
        _secondsSinceGain = 0f;
    }

    public bool TrySpend(float amount)
    {
        if (Current < amount)
        {
            return false;
        }

        Current -= amount;
        return true;
    }

    public float SpendAll()
    {
        var spent = Current;
        Current = 0f;
        return spent;
    }

    public void Tick(float elapsedSeconds)
    {
        _secondsSinceGain += elapsedSeconds;
        if (_secondsSinceGain < definition.DecayDelaySeconds)
        {
            return;
        }

        Current = Math.Max(0f, Current - definition.DecayPerSecond * elapsedSeconds);
    }
}
