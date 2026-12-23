using ArpgBase.Core;
using ArpgBase.Items;

namespace ArpgBase.Inspection;

public sealed class ItemInspector(GameCatalog catalog)
{
    private const int MaximumItemLevel = 100;
    private const int SealedAffixCount = 1;
    private const float BalanceTolerance = 1.25f;
    private const float RoundingTolerance = 0.01f;

    private readonly GemSocketer _socketer = new(catalog);

    public string? FindProblem(ItemInstance? item, ItemInstance? acceptedItem = null)
    {
        if (item is null)
        {
            return "item vazio";
        }

        var definition = catalog.FindItem(item.DefinitionId ?? string.Empty);
        var rarity = catalog.Rarities.FirstOrDefault(candidate => candidate.Id == item.RarityId);
        if (definition is null || rarity is null)
        {
            return $"item desconhecido {item.DefinitionId}/{item.RarityId}";
        }

        if (item.ItemLevel is < 1 or > MaximumItemLevel)
        {
            return $"{definition.Id} com nível {item.ItemLevel}";
        }

        var previousItem = acceptedItem is not null && IsSameBase(item, acceptedItem) ? acceptedItem : null;
        return FindSocketProblem(item, previousItem, definition, rarity)
            ?? (HasSameStats(item, previousItem) ? null : FindStatProblem(item, definition, rarity));
    }

    private string? FindSocketProblem(
        ItemInstance item, ItemInstance? previousItem, ItemDefinition definition, RarityDefinition rarity)
    {
        var maximumSocketCount = Math.Max(rarity.MaximumSockets, previousItem?.SocketCount ?? 0);
        if (item.SocketCount < 0 || item.SocketCount > maximumSocketCount)
        {
            return $"{definition.Id} com {item.SocketCount} encaixes";
        }

        if (item.SocketedGems.Count > item.SocketCount)
        {
            return $"{definition.Id} com mais gemas do que encaixes";
        }

        var knownGems = previousItem?.SocketedGems ?? [];
        return item.SocketedGems.Any(socketed => !knownGems.Contains(socketed) && IsImpossibleGem(item, socketed))
            ? $"{definition.Id} com gema impossível"
            : null;
    }

    private bool IsImpossibleGem(ItemInstance item, SocketedGem? socketed)
    {
        return socketed?.Roll is null
            || catalog.FindGem(socketed.GemId ?? string.Empty) is not { } gem
            || socketed.Roll.Stat != gem.Range.Stat
            || IsAbove(socketed.Roll.Value, _socketer.CalculateRoll(item, gem).Value);
    }

    private string? FindStatProblem(ItemInstance item, ItemDefinition definition, RarityDefinition rarity)
    {
        var maximumStatCount = 1 + rarity.AffixCount + (item.IsSealed ? SealedAffixCount : 0);
        if (item.Stats is null || item.Stats.Contains(null!) || item.Stats.Count is 0 || item.Stats.Count > maximumStatCount)
        {
            return $"{definition.Id} com {item.Stats?.Count ?? 0} atributos";
        }

        if (item.Stats.DistinctBy(roll => roll.Stat).Count() != item.Stats.Count)
        {
            return $"{definition.Id} com atributo repetido";
        }

        var impossibleRoll = item.Stats.FirstOrDefault(roll =>
            FindMaximum(roll.Stat, item, definition, rarity) is not { } maximum || IsAbove(roll.Value, maximum));
        return impossibleRoll is null
            ? null
            : $"{definition.Id} com {impossibleRoll.Stat} {impossibleRoll.Value}";
    }

    private float? FindMaximum(StatType stat, ItemInstance item, ItemDefinition definition, RarityDefinition rarity)
    {
        return catalog.Affixes
            .Where(affix => affix.CanRollOn(definition))
            .Select(affix => affix.Range)
            .Append(definition.BaseStat)
            .Where(range => range.Stat == stat)
            .Select(range => (float?)StatScaling.CalculateBounds(range, rarity, item.ItemLevel).Maximum)
            .Max();
    }

    private static bool IsSameBase(ItemInstance item, ItemInstance acceptedItem)
    {
        return item.DefinitionId == acceptedItem.DefinitionId
            && item.RarityId == acceptedItem.RarityId
            && item.ItemLevel == acceptedItem.ItemLevel;
    }

    private static bool HasSameStats(ItemInstance item, ItemInstance? previousItem)
    {
        return previousItem is not null && item.Stats is not null && item.Stats.SequenceEqual(previousItem.Stats);
    }

    private static bool IsAbove(float value, float maximum)
    {
        return !float.IsFinite(value) || value < 0f || value > maximum * BalanceTolerance + RoundingTolerance;
    }
}
