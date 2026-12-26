namespace ArpgBase.Players;

public enum CompanionAccessory
{
    None,
    Leaf,
    SailorHat,
    Scarf,
    Flame,
    Moon,
    Horns,
    Crown
}

public sealed record CompanionOutfit(
    string Id,
    string Name,
    string BodyHex,
    string ShadeHex,
    string LightHex,
    string TrimHex,
    string WingHex,
    string WingEdgeHex,
    CompanionAccessory Accessory,
    CosmeticUnlock Unlock,
    int Amount,
    string? TargetId = null) : ICosmetic;
