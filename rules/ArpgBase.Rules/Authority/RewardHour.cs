namespace ArpgBase.Authority;

public sealed record RewardHour(
    DateTimeOffset StartedAt,
    int Kills = 0,
    int Bosses = 0,
    int Treasures = 0,
    int RiftCompletions = 0,
    int RiftBosses = 0,
    int TormentedBosses = 0);
