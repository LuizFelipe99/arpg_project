using ArpgBase.World;
using Godot;

namespace ArpgBase.Core;

public sealed class TestGrounds(GameCatalog catalog)
{
    public const Key OpenKey = Key.F9;

    private const string ZoneId = "test_grounds";
    private const string ZoneName = "Campo de Testes";
    private const int PackCount = 6;

    public static bool IsAvailable => OS.IsDebugBuild();

    public static bool Contains(ZoneDefinition definition) => definition.Id == ZoneId;

    public ZoneDefinition CreateZone(int characterLevel)
    {
        var baseZone = catalog.Zones.First(zone => zone.Kind == ZoneKind.Hunt);
        return baseZone with
        {
            Id = ZoneId,
            Name = ZoneName,
            NextZoneId = null,
            Level = Math.Max(baseZone.Level, characterLevel),
            PackCount = PackCount,
            Specialty = null
        };
    }
}
