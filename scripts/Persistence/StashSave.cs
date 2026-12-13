using ArpgBase.Items;

namespace ArpgBase.Persistence;

public sealed record StashSave
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
    public List<StashTabSave> Tabs { get; init; } = [];
}

public sealed record StashTabSave
{
    public string Name { get; init; } = "Aba";
    public string ColorHex { get; init; } = "c8a26a";
    public Dictionary<int, ItemInstance> Items { get; init; } = [];
    public StashTabAffinity? Affinity { get; init; }
}
