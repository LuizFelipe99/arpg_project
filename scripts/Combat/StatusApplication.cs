namespace ArpgBase.Combat;

public enum StatusKind
{
    Burn,
    Bleed,
    Stun,
    Chill,
    Freeze,
    Curse,
    Poison
}

[Flags]
public enum StatusMask
{
    None = 0,
    Burning = 1,
    Bleeding = 2,
    Stunned = 4,
    Chilled = 8,
    Frozen = 16,
    Cursed = 32,
    Poisoned = 64
}

public readonly record struct StatusApplication(StatusKind Kind, float Value);
