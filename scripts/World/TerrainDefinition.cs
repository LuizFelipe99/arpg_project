namespace ArpgBase.World;

public sealed record TerrainSurface(
    string Material,
    string DarkColor,
    string BaseColor,
    string LightColor,
    IReadOnlyList<string>? AccentColors = null);

public sealed record TerrainDefinition(
    string Id,
    TerrainSurface Floor,
    TerrainSurface Wild,
    TerrainSurface Cliff,
    TerrainSurface Paved);
