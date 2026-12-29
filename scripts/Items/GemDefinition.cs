namespace ArpgBase.Items;

public sealed record GemQuality(string Name, string FeminineName, float Power, float DropWeight);

public sealed record GemType(
    string Id,
    string Name,
    bool IsFeminine,
    StatType Stat,
    float PerfectValue,
    bool ScalesWithLevel,
    string ColorHex,
    int FullPowerLevel = 0);

public sealed record GemRules(
    int StackLimit,
    float EliteDropChance,
    float BossDropChance,
    float NormalDropChance,
    long SocketRemovalGoldCost,
    long UpgradeGoldCost,
    IReadOnlyList<GemQuality> Qualities,
    IReadOnlyList<GemType> Types)
{
    public float GetDropChance(LootQuality quality)
    {
        return quality switch
        {
            LootQuality.Elite => EliteDropChance,
            LootQuality.Boss => BossDropChance,
            _ => NormalDropChance
        };
    }
}

public sealed record GemDefinition(GemType Type, int QualityIndex, GemQuality Quality, int MaximumQualityIndex)
{
    public string Id => CreateId(Type.Id, QualityIndex);
    public string Name => IsTranslating ? $"{QualityName} {Type.Name}" : $"{Type.Name} {QualityName}";
    public string IconPath => $"res://assets/gems/gem_{Type.Id}_{QualityIndex + 1}.png";
    public string ColorHex => Type.ColorHex;
    public bool CanUpgrade => QualityIndex < MaximumQualityIndex;

    public StatRange Range => new(
        Type.Stat,
        Type.PerfectValue * Quality.Power,
        Type.PerfectValue * Quality.Power,
        Type.ScalesWithLevel,
        Type.FullPowerLevel);

    private string QualityName => Type.IsFeminine ? Quality.FeminineName : Quality.Name;

    public static string CreateId(string typeId, int qualityIndex) => $"gem_{typeId}_{qualityIndex + 1}";
}
