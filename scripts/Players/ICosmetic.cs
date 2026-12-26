namespace ArpgBase.Players;

public enum CosmeticUnlock
{
    Always,
    CompletedAct,
    ClearedDifficulty,
    RiftLevel,
    ParagonLevel,
    TormentSeals
}

public interface ICosmetic
{
    string Id { get; }
    string Name { get; }
    CosmeticUnlock Unlock { get; }
    int Amount { get; }
    string? TargetId { get; }
}
