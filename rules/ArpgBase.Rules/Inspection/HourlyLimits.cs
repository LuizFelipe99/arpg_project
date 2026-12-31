namespace ArpgBase.Inspection;

public sealed record HourlyLimits(
    int Kills,
    int Bosses,
    int Treasures,
    int RiftCompletions,
    int RiftBosses,
    int TormentedBosses);
