using ArpgBase.Items;

namespace ArpgBase.Authority;

public sealed record PaceWindow(DateTimeOffset StartedAt, int Kills = 0, int Items = 0, long Gold = 0L, bool IsReported = false, int Rewards = 0);

public sealed record AccountLedger
{
    public List<ItemInstance> LooseItems { get; init; } = [];
    public Dictionary<string, int> LooseCurrencies { get; init; } = [];
    public long LooseGold { get; init; }
    public Guid? MerchantCustomerId { get; init; }
    public MerchantSave Merchant { get; init; } = new();
    public List<string> RewardedContracts { get; init; } = [];
    public PaceWindow? Pace { get; init; }
    public RewardHour? RewardHour { get; init; }
    public Dictionary<string, int> ContractDeeds { get; init; } = [];
    public List<DateTimeOffset> CharacterCreations { get; init; } = [];
    public DateTimeOffset? MerchantRestockedAt { get; init; }
}
