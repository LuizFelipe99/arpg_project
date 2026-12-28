namespace ArpgBase.Online;

public readonly record struct MemberVitals(float Health, float MaximumHealth, float Mana, float MaximumMana)
{
    public bool IsValid => IsValidPair(Health, MaximumHealth) && IsValidPair(Mana, MaximumMana);
    public bool IsDown => Health <= 0f;
    public float HealthRatio => Health / MaximumHealth;
    public float ManaRatio => Mana / MaximumMana;

    private static bool IsValidPair(float current, float maximum)
    {
        return float.IsFinite(current) && float.IsFinite(maximum) && current >= 0f && maximum > 0f;
    }
}
