namespace ArpgBase.Items;

public enum ItemPowerKind
{
    Executioner,
    FirstStrike,
    Affliction,
    LastStand,
    Overflow,
    Revenge,
    Acrobat,
    Frenzy,
    Precision,
    Crescendo,
    TimeHarvest,
    BloodPact
}

public sealed record UniquePower(ItemPowerKind Kind, float Value);

public sealed record ItemPowerDefinition(
    ItemPowerKind Kind,
    string Name,
    string Description,
    string ColorHex,
    float Threshold = 0f,
    int MaximumCharge = 0,
    float HoldSeconds = 0f)
{
    public string Describe(float value)
    {
        return Description
            .Replace("{percent}", $"{MathF.Round(value * 100f):0}%")
            .Replace("{value}", $"{value:0.##}")
            .Replace("{threshold}", $"{MathF.Round(Threshold * 100f):0}%")
            .Replace("{charges}", $"{MaximumCharge}")
            .Replace("{seconds}", $"{HoldSeconds:0.##}");
    }
}
