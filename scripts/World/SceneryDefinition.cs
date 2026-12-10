namespace ArpgBase.World;

public sealed record SceneryProp(string TexturePath, float Weight);

public sealed record SceneryDefinition(
    string Id,
    float PropScale,
    string FringeTexturePath,
    float DetailChance,
    IReadOnlyList<SceneryProp> Trees,
    IReadOnlyList<SceneryProp> Bushes,
    IReadOnlyList<SceneryProp> Boulders,
    IReadOnlyList<SceneryProp> Details,
    IReadOnlyList<SceneryProp> Houses,
    string? WorkbenchTexturePath = null);
