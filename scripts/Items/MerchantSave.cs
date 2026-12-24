namespace ArpgBase.Items;

public sealed record MerchantSave
{
    public List<ItemInstance> Stock { get; init; } = [];
    public List<ItemInstance> SoldItems { get; init; } = [];
    public Dictionary<Guid, long> AgreedPrices { get; init; } = [];
}
