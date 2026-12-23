namespace ArpgBase.World;

public sealed record AtmosphereLayer(
    IReadOnlyList<string> Colors,
    int ParticleCount,
    float LifetimeSeconds,
    float DirectionDegrees,
    float SpreadDegrees,
    float MinimumSpeed,
    float MaximumSpeed,
    float MinimumSize,
    float MaximumSize,
    bool IsGlowing = false);

public sealed record AtmosphereDefinition(
    string Id,
    IReadOnlyList<string> SceneryIds,
    IReadOnlyList<AtmosphereLayer> Layers);
