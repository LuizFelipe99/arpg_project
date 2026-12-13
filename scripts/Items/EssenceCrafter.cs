using ArpgBase.Core;

namespace ArpgBase.Items;

public sealed class EssenceCrafter(GameCatalog catalog, LootGenerator lootGenerator)
{
    private const int BaseStatIndex = 0;

    private readonly ItemStatMeasurer _measurer = new(catalog);

    public string? FindRejection(ItemInstance item, EssenceDefinition essence)
    {
        if (essence.Effect is EssenceEffect.RerollAffixes or EssenceEffect.RerollValues
            && catalog.GetRarity(item.RarityId).AffixCount == 0)
        {
            return "Itens comuns não têm bônus para mudar.";
        }

        return essence.Effect switch
        {
            EssenceEffect.RerollAffixes => FindAffixRejection(item),
            EssenceEffect.RerollValues => FindValueRejection(item),
            EssenceEffect.OpenSocket => FindOpeningRejection(item),
            EssenceEffect.SealSocket => FindSealRejection(item),
            _ => "Essência desconhecida."
        };
    }

    public IReadOnlyList<MeasuredStat> MeasureAffixes(ItemInstance item)
    {
        return _measurer.Measure(item).Skip(BaseStatIndex + 1).ToList();
    }

    public IReadOnlyList<StatRangePreview> ListPossibleAffixes(ItemInstance item)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var rarity = catalog.GetRarity(item.RarityId);
        return lootGenerator.ListAvailableAffixes(definition, rarity)
            .Select(affix => new StatRangePreview(
                affix.Range.Stat, StatScaling.CalculateBounds(affix.Range, rarity, item.ItemLevel)))
            .DistinctBy(preview => preview.Stat)
            .ToList();
    }

    public int CountRolledAffixes(ItemInstance item)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var distinctStatCount = lootGenerator.ListAvailableAffixes(definition, catalog.GetRarity(item.RarityId))
            .Select(affix => affix.Range.Stat)
            .Distinct()
            .Count();
        return Math.Min(catalog.GetRarity(item.RarityId).AffixCount, distinctStatCount);
    }

    public ItemInstance? Apply(ItemInstance item, EssenceDefinition essence)
    {
        if (FindRejection(item, essence) is not null)
        {
            return null;
        }

        return essence.Effect switch
        {
            EssenceEffect.RerollAffixes => RerollAffixes(item),
            EssenceEffect.RerollValues => RerollValues(item),
            EssenceEffect.OpenSocket => item with { SocketCount = item.SocketCount + 1 },
            EssenceEffect.SealSocket => SealSocket(item),
            _ => null
        };
    }

    public IReadOnlyList<StatRangePreview> ListSealAffixes(ItemInstance item)
    {
        var presentStats = item.Stats.Select(roll => roll.Stat).ToHashSet();
        return ListPossibleAffixes(item).Where(preview => !presentStats.Contains(preview.Stat)).ToList();
    }

    private string? FindOpeningRejection(ItemInstance item)
    {
        var maximumSockets = catalog.GetRarity(item.RarityId).MaximumSockets;
        return item.SocketCount >= maximumSockets
            ? $"O item já tem o máximo de encaixes da raridade ({maximumSockets})."
            : null;
    }

    private string? FindSealRejection(ItemInstance item)
    {
        if (item.IsSealed)
        {
            return "Este item já foi selado uma vez.";
        }

        if (item.FreeSocketCount == 0)
        {
            return "O item não tem encaixe vazio. Encaixe com gema não pode ser fechado.";
        }

        return ListSealAffixes(item).Count == 0 ? "Nenhum bônus novo pode sair neste item." : null;
    }

    private ItemInstance SealSocket(ItemInstance item)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var rarity = catalog.GetRarity(item.RarityId);
        var presentStats = item.Stats.Select(roll => roll.Stat).ToHashSet();
        var candidates = lootGenerator.ListAvailableAffixes(definition, rarity)
            .Where(affix => !presentStats.Contains(affix.Range.Stat))
            .ToList();
        var extraRoll = lootGenerator.RollAffix(candidates, rarity, item.ItemLevel);
        return item with
        {
            Stats = [.. item.Stats, extraRoll],
            SocketCount = item.SocketCount - 1,
            IsSealed = true
        };
    }

    private string? FindAffixRejection(ItemInstance item)
    {
        return CountRolledAffixes(item) == 0 ? "Nenhum bônus pode sair neste item." : null;
    }

    private string? FindValueRejection(ItemInstance item)
    {
        var hasVariableAffix = MeasureAffixes(item)
            .Any(measured => measured is { Range: not null, Bounds.HasSpread: true });
        return hasVariableAffix ? null : "Nenhum bônus deste item tem faixa para sortear.";
    }

    private ItemInstance RerollAffixes(ItemInstance item)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var rarity = catalog.GetRarity(item.RarityId);
        var affixCount = rarity.AffixCount + (item.IsSealed ? 1 : 0);
        List<StatRoll> rerolledStats =
            [item.Stats[BaseStatIndex], .. lootGenerator.RollAffixes(definition, rarity, item.ItemLevel, affixCount)];
        return item with { Stats = rerolledStats };
    }

    private ItemInstance RerollValues(ItemInstance item)
    {
        var rarity = catalog.GetRarity(item.RarityId);
        var rerolledStats = _measurer.Measure(item)
            .Select((measured, statIndex) => statIndex == BaseStatIndex || measured.Range is null
                ? measured.Roll
                : lootGenerator.RollStat(measured.Range, rarity, item.ItemLevel))
            .ToList();
        return item with { Stats = rerolledStats };
    }
}

public sealed record StatRangePreview(StatType Stat, StatBounds Bounds);
