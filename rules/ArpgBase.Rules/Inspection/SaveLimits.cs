using System.Text.Json;
using ArpgBase.Core;

namespace ArpgBase.Inspection;

public sealed record SaveLimits(
    int MaximumRiftLevel,
    int MaximumTreasureItems,
    float MaximumTreasureGoldMultiplier,
    int MaximumEssenceRolls,
    float MaximumExtraRarityBonus,
    int LootSourcesPerRequest,
    int LooseItemCapacity,
    int UnsuspiciousKillsPerMinute,
    int UnsuspiciousItemsPerMinute,
    long UnsuspiciousGoldPerMinute,
    int MaximumKillsPerMinute,
    int MaximumRewardsPerMinute,
    HourlyLimits Hourly,
    int ContractProofStartWeek,
    int MaximumContractPaymentsPerWeek,
    int MaximumCharactersCreatedPerDay,
    int MerchantRestockSeconds)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static SaveLimits Load()
    {
        return JsonSerializer.Deserialize<SaveLimits>(GameTables.ReadText("save_limits"), SerializerOptions)!;
    }
}
