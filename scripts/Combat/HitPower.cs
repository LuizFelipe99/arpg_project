namespace ArpgBase.Combat;

public readonly record struct HitPower(Element Element, float Multiplier)
{
    public float CriticalChanceBonus { get; init; }
    public float CriticalDamageBonus { get; init; }
    public float EffectBonus { get; init; }
    public float FreezeSeconds { get; init; }
    public float HealingFraction { get; init; }
    public float ExecutionThreshold { get; init; }
    public bool SkipsEffect { get; init; }
    public bool IsDeathEffect { get; init; }
    public float ArmorDamageRatio { get; init; }
    public float ResourceGain { get; init; }
    public float TauntSeconds { get; init; }
}
