using ArpgBase.World;
using Godot;

namespace ArpgBase.Core;

public sealed class TestGrounds(GameCatalog catalog)
{
    public const Key OpenKey = Key.F9;
    public const int CopiesPerMechanic = 3;

    private const string ZoneId = "test_grounds";
    private static string ZoneName => Localize("Campo de Testes");
    private const int Width = 72;
    private const int Height = 52;
    private const int RoomCount = 12;
    private const int PackCount = 18;
    private const int MinimumPackSize = 2;
    private const int MaximumPackSize = 4;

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
            Width = Width,
            Height = Height,
            RoomCount = RoomCount,
            PackCount = PackCount,
            MinimumPackSize = MinimumPackSize,
            MaximumPackSize = MaximumPackSize,
            Specialty = null
        };
    }
}
