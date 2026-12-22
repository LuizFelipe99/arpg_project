namespace ArpgBase.Rifts;

public sealed record RiftBossMechanic(string Name, string Description);

public sealed record RiftBossDefinition(
    string Id,
    string EnemyId,
    int UnlockRiftLevel,
    string ArenaName,
    string BaseLairId,
    string TileTexturePath,
    string SceneryId,
    string AmbientColor,
    string LightColor,
    string ColorHex,
    IReadOnlyList<RiftBossMechanic> Mechanics,
    RiftReward Reward,
    RiftBossMechanic? TormentMechanic = null,
    bool IsFinal = false);
