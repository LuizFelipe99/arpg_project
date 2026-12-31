using ArpgBase.Items;

namespace ArpgBase.Actions;

public enum LootHighlight
{
    None,
    Unique,
    Build,
    Profane,
    Heroic
}

public sealed record LootItem(
    ItemInstance Item, LootHighlight Highlight = LootHighlight.None, int SpreadIndex = 0, int SpreadCount = 0);

public sealed record LootBundle
{
    public List<LootItem> Items { get; init; } = [];
    public List<PotionType> Potions { get; init; } = [];
    public List<string> CurrencyIds { get; init; } = [];
    public List<long> Gold { get; init; } = [];
    public float Experience { get; set; }
    public string? FragmentBossId { get; set; }
    public int FragmentCount { get; set; }
    public string? TormentKeyBossId { get; set; }
}
