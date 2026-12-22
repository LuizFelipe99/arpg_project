using ArpgBase.Rifts;

namespace ArpgBase.Online;

public sealed record Expedition(
    int Id,
    string ZoneId,
    string DifficultyId,
    int Seed,
    int RiftLevel = 0,
    int RiftAct = 0,
    RiftFightMode RiftMode = RiftFightMode.Normal)
{
    private const string PlacePrefix = "map:";

    public RiftTicket? Rift => RiftLevel > 0 ? new RiftTicket(RiftLevel, RiftAct, RiftMode) : null;

    public static string DescribePlace(int expeditionId) => PlacePrefix + expeditionId;
}
