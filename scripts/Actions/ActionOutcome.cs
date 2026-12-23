using ArpgBase.Items;

namespace ArpgBase.Actions;

public sealed record ActionOutcome
{
    public bool IsCompleted { get; init; }
    public string FailureReason { get; init; } = string.Empty;
    public MerchantResult MerchantResult { get; init; } = MerchantResult.Failed;
    public ItemInstance? Item { get; init; }
    public int ReturnedGemCount { get; init; }
    public bool IsWaitingForPartner { get; init; }
    public Guid? CreatedCharacterId { get; init; }
    public MerchantSave? Merchant { get; init; }
    public List<LootBundle> Loot { get; init; } = [];

    public static ActionOutcome Complete(ItemInstance? item = null) => new() { IsCompleted = true, Item = item };

    public static ActionOutcome Fail(string reason) => new() { FailureReason = reason };

    public static ActionOutcome From(MerchantResult result)
    {
        return new ActionOutcome { IsCompleted = result == MerchantResult.Completed, MerchantResult = result };
    }
}
