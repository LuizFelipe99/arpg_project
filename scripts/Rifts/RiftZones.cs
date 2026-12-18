using ArpgBase.World;

namespace ArpgBase.Rifts;

public static class RiftZones
{
    public const string MapId = "rift_map";
    public const string ArenaId = "rift_arena";
    public const string DifficultyId = "rift";

    public static bool IsRift(ZoneDefinition zone) => zone.Id is MapId or ArenaId;

    public static bool IsMap(ZoneDefinition zone) => zone.Id == MapId;

    public static bool IsArena(ZoneDefinition zone) => zone.Id == ArenaId;
}
