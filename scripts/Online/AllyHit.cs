using ArpgBase.Combat;
using Godot;

namespace ArpgBase.Online;

public readonly record struct AllyHit(
    int NetworkId, float Amount, Vector2 Direction, Element Element, bool IsCritical, bool IsPeriodic)
{
    private const int ElementMask = 0xFF;
    private const int CriticalFlag = 1 << 8;
    private const int PeriodicFlag = 1 << 9;

    public int Traits => (int)Element | (IsCritical ? CriticalFlag : 0) | (IsPeriodic ? PeriodicFlag : 0);

    public bool IsValid => float.IsFinite(Amount) && Amount >= 0f && Direction.IsFinite() && Enum.IsDefined(Element);

    public static AllyHit Read(int networkId, float amount, Vector2 direction, int traits)
    {
        return new AllyHit(
            networkId,
            amount,
            direction,
            (Element)(traits & ElementMask),
            (traits & CriticalFlag) != 0,
            (traits & PeriodicFlag) != 0);
    }
}
