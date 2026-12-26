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

public enum AuraUnlock
{
    Always,
    CompletedAct,
    ClearedDifficulty,
    RiftLevel,
    ParagonLevel,
    TormentSeals
}

public sealed record AuraDefinition(
    string Id,
    string Name,
    AuraStyle Style,
    IReadOnlyList<string> ColorHexes,
    AuraUnlock Unlock,
    int Amount,
    string? TargetId = null);
