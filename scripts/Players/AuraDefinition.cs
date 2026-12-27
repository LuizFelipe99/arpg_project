namespace ArpgBase.Players;

public enum AuraStyle
{
    None,
    RisingMotes,
    FallingMotes,
    Ripples,
    Crown,
    Wisps,
    Sigil,
    Shards,
    Clock
}

public sealed record AuraDefinition(
    string Id,
    string Name,
    AuraStyle Style,
    IReadOnlyList<string> ColorHexes,
    CosmeticUnlock Unlock,
    int Amount,
    string? TargetId = null) : ICosmetic;
