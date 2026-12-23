using System.Text.Json;
using ArpgBase.Core;

namespace ArpgBase.Inspection;

public sealed record SaveLimits(
    int MaximumFirstLevel,
    int UnsuspiciousLevelGain,
    float UnsuspiciousLevelsPerMinute,
    long UnsuspiciousGoldGain,
    float UnsuspiciousGoldPerMinute)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static SaveLimits Load()
    {
        return JsonSerializer.Deserialize<SaveLimits>(GameTables.ReadText("save_limits"), SerializerOptions)!;
    }

    public bool IsLevelGainSuspicious(int gainedLevels, TimeSpan elapsedTime)
    {
        return gainedLevels > UnsuspiciousLevelGain + UnsuspiciousLevelsPerMinute * elapsedTime.TotalMinutes;
    }

    public bool IsGoldGainSuspicious(long gainedGold, TimeSpan elapsedTime)
    {
        return gainedGold > UnsuspiciousGoldGain + UnsuspiciousGoldPerMinute * elapsedTime.TotalMinutes;
    }
}
