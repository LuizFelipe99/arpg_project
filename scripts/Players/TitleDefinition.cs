namespace ArpgBase.Players;

public sealed record TitleDefinition(
    string Id,
    string Name,
    string Color,
    CosmeticUnlock Unlock,
    int Amount,
    string? TargetId = null) : ICosmetic
{
    public bool IsEmpty => Unlock == CosmeticUnlock.Always;
}
