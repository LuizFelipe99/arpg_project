namespace ArpgBase.Combat;

public enum Element
{
    Arcane,
    Fire,
    Ice,
    Lightning,
    Death,
    Poison,
    Physical
}

public sealed record ElementDefinition(
    Element Element,
    string Name,
    string ColorHex,
    string EdgeColorHex,
    string CoreColorHex,
    string EffectName,
    string EffectDescription,
    float EffectPower)
{
    public ElementColors Colors => new(EdgeColorHex, ColorHex, CoreColorHex);
}
