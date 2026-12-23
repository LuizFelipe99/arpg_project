namespace ArpgBase.World;

public enum ZoneKind
{
    Town,
    Hunt,
    Boss
}

public enum MapLayout
{
    Open,
    Dungeon
}

public sealed record ZoneEnemy(string EnemyId, float Weight);

public readonly record struct MapPosition(float X, float Y);

public sealed record ZoneDefinition(
    string Id,
    string Name,
    int Act,
    ZoneKind Kind,
    int Level,
    string TileTexturePath,
    string AmbientColor,
    string LightColor,
    string? NextZoneId,
    MapPosition MapPosition,
    bool IsInitiallyUnlocked,
    int Width,
    int Height,
    int RoomCount,
    float Roughness,
    int PackCount,
    int MinimumPackSize,
    int MaximumPackSize,
    float EliteChance,
    IReadOnlyList<ZoneEnemy> Enemies,
    string? EntranceTexturePath = null,
    string? HouseTexturePath = null,
    string? PoolTexturePath = null,
    string? SceneryId = null,
    LootSpecialty? Specialty = null,
    MapLayout Layout = MapLayout.Open,
    LiquidFeature? Liquid = null,
    float? HeroLightEnergy = null)
{
    public bool IsTown => Kind == ZoneKind.Town;
}
