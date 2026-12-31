using ArpgBase.Core;

namespace ArpgBase.Items;

public sealed class ItemIntegrity(GameCatalog catalog)
{
    private const int MaximumItemLevel = 1000;
    private const int MaximumStatCount = 24;
    private const int MaximumSocketCount = 8;
    private const float MaximumStatValue = 1_000_000f;

    public bool IsWellFormed(ItemInstance? item)
    {
        return item is { Stats: { Count: <= MaximumStatCount } stats, DefinitionId: not null, RarityId: not null }
            && item.Id != Guid.Empty
            && catalog.Recognizes(item)
            && item.ItemLevel is >= 0 and <= MaximumItemLevel
            && item.SocketCount is >= 0 and <= MaximumSocketCount
            && item.SocketedGems.Count <= MaximumSocketCount
            && stats.All(IsWellFormed)
            && item.SocketedGems.All(IsWellFormed);
    }

    private bool IsWellFormed(SocketedGem? gem)
    {
        return gem is { GemId: not null } && catalog.FindGem(gem.GemId) is not null && IsWellFormed(gem.Roll);
    }

    private static bool IsWellFormed(StatRoll? roll)
    {
        return roll is not null
            && Enum.IsDefined(roll.Stat)
            && float.IsFinite(roll.Value)
            && Math.Abs(roll.Value) <= MaximumStatValue;
    }
}
