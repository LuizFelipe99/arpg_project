using ArpgBase.Core;
using ArpgBase.Players;

namespace ArpgBase.Items;

public sealed class EssenceCrafter(GameCatalog catalog, LootGenerator lootGenerator, CharacterClass characterClass)
{
    private readonly ItemStatMeasurer _measurer = new(catalog);

    public string? FindRejection(ItemInstance item, EssenceDefinition essence)
    {
        if (item.IsUnidentified)
        {
            return ItemInstance.UnidentifiedRejection;
        }

        if (essence.Effect is EssenceEffect.RerollAffixes or EssenceEffect.RerollValues
            && catalog.GetRarity(item.RarityId).AffixCount == 0)
        {
            return Localize("Itens comuns não têm bônus para mudar.");
        }

        return essence.Effect switch
        {
            EssenceEffect.RerollAffixes => FindAffixRejection(item),
            EssenceEffect.RerollValues => FindValueRejection(item),
            EssenceEffect.OpenSocket => FindOpeningRejection(item),
            EssenceEffect.SealSocket => FindSealRejection(item),
            EssenceEffect.AnchorAffix => FindAnchorRejection(item),
            EssenceEffect.MutateAffix => FindMutationRejection(item),
            EssenceEffect.AscendRarity => FindAscensionRejection(item),
            EssenceEffect.BindSet => FindBondRejection(item),
            _ => Localize("Essência desconhecida.")
        };
    }

    public IReadOnlyList<StatRoll> ListChoosableAffixes(ItemInstance item, EssenceDefinition essence)
    {
        var affixes = ListAffixes(item);
        return essence.Effect switch
        {
            EssenceEffect.AnchorAffix => affixes.ToList(),
            EssenceEffect.MutateAffix => ListMutableAffixes(item),
            _ => []
        };
    }

    public IReadOnlyList<StatRangePreview> ListMutationAffixes(ItemInstance item)
    {
        return ListSealAffixes(item);
    }

    public RarityDefinition? FindAscendedRarity(ItemInstance item)
    {
        var rarity = catalog.GetRarity(item.RarityId);
        return rarity.IsUnique || rarity.AscendsToId is not { } ascendedRarityId
            ? null
            : catalog.GetRarity(ascendedRarityId);
    }

    public int CountAscensionAffixes(ItemInstance item, RarityDefinition ascendedRarity)
    {
        var targetAffixCount = ascendedRarity.AffixCount + (item.IsSealed ? 1 : 0);
        return Math.Max(0, targetAffixCount - CountCurrentAffixes(item));
    }

    public IReadOnlyList<MeasuredStat> MeasureAffixes(ItemInstance item)
    {
        return _measurer.Measure(item).Skip(CountImplicits(item)).ToList();
    }

    public IReadOnlyList<StatRangePreview> ListPossibleAffixes(ItemInstance item)
    {
        return ListPossibleAffixes(item, catalog.GetRarity(item.RarityId));
    }

    private IReadOnlyList<StatRangePreview> ListPossibleAffixes(ItemInstance item, RarityDefinition rarity)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        return lootGenerator.ListAvailableAffixes(definition, rarity, item.ItemLevel)
            .Select(affix => new StatRangePreview(
                affix.Range.Stat, StatScaling.CalculateBounds(affix.Range, rarity, item.ItemLevel)))
            .DistinctBy(preview => preview.Stat)
            .ToList();
    }

    public int CountRolledAffixes(ItemInstance item)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var distinctStatCount = lootGenerator.ListAvailableAffixes(definition, catalog.GetRarity(item.RarityId), item.ItemLevel)
            .Select(affix => affix.Range.Stat)
            .Distinct()
            .Count();
        return Math.Min(catalog.GetRarity(item.RarityId).AffixCount, distinctStatCount);
    }

    public ItemInstance? Apply(ItemInstance item, EssenceDefinition essence, StatType? chosenStat = null)
    {
        if (FindRejection(item, essence) is not null)
        {
            return null;
        }

        if (essence.RequiresAffixChoice && !IsChoosable(item, essence, chosenStat))
        {
            return null;
        }

        return essence.Effect switch
        {
            EssenceEffect.RerollAffixes => RerollAffixes(item),
            EssenceEffect.RerollValues => RerollValues(item),
            EssenceEffect.OpenSocket => item with { SocketCount = item.SocketCount + 1 },
            EssenceEffect.SealSocket => SealSocket(item),
            EssenceEffect.AnchorAffix => item with { AnchoredStat = chosenStat },
            EssenceEffect.MutateAffix => MutateAffix(item, chosenStat!.Value),
            EssenceEffect.AscendRarity => AscendRarity(item),
            EssenceEffect.BindSet => BindSet(item),
            _ => null
        };
    }

    private bool IsChoosable(ItemInstance item, EssenceDefinition essence, StatType? chosenStat)
    {
        return chosenStat is { } stat && ListChoosableAffixes(item, essence).Any(roll => roll.Stat == stat);
    }

    public IEnumerable<StatRoll> ListAffixes(ItemInstance item) => item.Stats.Skip(CountImplicits(item));

    private int CountImplicits(ItemInstance item) => catalog.GetItem(item.DefinitionId).ImplicitCount;

    private List<StatRoll> ListMutableAffixes(ItemInstance item)
    {
        return ListAffixes(item).Where(roll => roll.Stat != item.AnchoredStat).ToList();
    }

    private int CountCurrentAffixes(ItemInstance item)
    {
        return item.Stats.Count - CountImplicits(item);
    }

    private static HashSet<StatType> CollectPresentStats(ItemInstance item)
    {
        return item.Stats.Select(roll => roll.Stat).ToHashSet();
    }

    private string? FindAnchorRejection(ItemInstance item)
    {
        if (CountCurrentAffixes(item) == 0)
        {
            return Localize("O item não tem bônus para travar.");
        }

        return item.AnchoredStat is { } anchoredStat
            ? Localize($"{StatFormatter.GetLabel(anchoredStat)} já está ancorado. O próximo Caos gasta a trava.")
            : null;
    }

    private string? FindMutationRejection(ItemInstance item)
    {
        if (CountCurrentAffixes(item) == 0)
        {
            return Localize("O item não tem bônus para trocar.");
        }

        if (ListMutableAffixes(item).Count == 0)
        {
            return Localize("O único bônus está ancorado. Use um Caos para gastar a trava.");
        }

        return ListMutationAffixes(item).Count == 0 ? Localize("Nenhum bônus novo pode sair neste item.") : null;
    }

    private string? FindAscensionRejection(ItemInstance item)
    {
        var rarity = catalog.GetRarity(item.RarityId);
        if (rarity.IsUnique)
        {
            return Localize("Itens únicos não mudam de raridade.");
        }

        return FindAscendedRarity(item) is null
            ? Localize($"A Ascensão sobe só de Mágico para Raro e de Raro para Lendário. Este item é {rarity.Name}.")
            : null;
    }

    private ItemInstance MutateAffix(ItemInstance item, StatType chosenStat)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var rarity = catalog.GetRarity(item.RarityId);
        var replacement = lootGenerator
            .RollAffixes(definition, rarity, item.ItemLevel, 1, CollectPresentStats(item))
            .First();
        var mutatedStats = item.Stats.Select(roll => roll.Stat == chosenStat ? replacement : roll).ToList();
        return item with { Stats = mutatedStats };
    }

    public IReadOnlyList<ItemDefinition> ListSetVersions(ItemInstance item)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        return catalog.BuildItems
            .Where(candidate => candidate.BaseItemId == definition.OriginalItemId && candidate.Id != definition.Id)
            .Where(candidate => catalog.IsSameFamily(candidate.ClassId, characterClass))
            .ToList();
    }

    private string? FindBondRejection(ItemInstance item)
    {
        var rarity = catalog.GetRarity(item.RarityId);
        if (rarity.IsUnique)
        {
            return Localize("Itens únicos não entram em conjuntos.");
        }

        if (rarity.AffixCount < catalog.BuildRules.MinimumAffixCount)
        {
            return Localize("Só itens Raros ou melhores viram peça de conjunto.");
        }

        return ListSetVersions(item).Count == 0
            ? Localize("Nenhum outro conjunto da sua classe usa esta peça.")
            : null;
    }

    private ItemInstance BindSet(ItemInstance item)
    {
        return item with { DefinitionId = lootGenerator.PickDefinition(ListSetVersions(item)).Id };
    }

    private ItemInstance AscendRarity(ItemInstance item)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var ascendedRarity = FindAscendedRarity(item)!;
        var addedAffixes = lootGenerator.RollAffixes(
            definition,
            ascendedRarity,
            item.ItemLevel,
            CountAscensionAffixes(item, ascendedRarity),
            CollectPresentStats(item));
        return item with { RarityId = ascendedRarity.Id, Stats = [.. item.Stats, .. addedAffixes] };
    }

    public IReadOnlyList<StatRangePreview> ListSealAffixes(ItemInstance item)
    {
        return ListNewAffixes(item, catalog.GetRarity(item.RarityId));
    }

    public IReadOnlyList<StatRangePreview> ListNewAffixes(ItemInstance item, RarityDefinition rarity)
    {
        var presentStats = CollectPresentStats(item);
        return ListPossibleAffixes(item, rarity).Where(preview => !presentStats.Contains(preview.Stat)).ToList();
    }

    private string? FindOpeningRejection(ItemInstance item)
    {
        var maximumSockets = catalog.GetRarity(item.RarityId).MaximumSockets;
        return item.SocketCount >= maximumSockets
            ? Localize($"O item já tem o máximo de encaixes da raridade ({maximumSockets}).")
            : null;
    }

    private string? FindSealRejection(ItemInstance item)
    {
        if (item.IsSealed)
        {
            return Localize("Este item já foi selado uma vez.");
        }

        if (item.FreeSocketCount == 0)
        {
            return Localize("O item não tem encaixe vazio. Encaixe com gema não pode ser fechado.");
        }

        return ListSealAffixes(item).Count == 0 ? Localize("Nenhum bônus novo pode sair neste item.") : null;
    }

    private ItemInstance SealSocket(ItemInstance item)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var rarity = catalog.GetRarity(item.RarityId);
        var presentStats = item.Stats.Select(roll => roll.Stat).ToHashSet();
        var candidates = lootGenerator.ListAvailableAffixes(definition, rarity, item.ItemLevel)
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
        return CountRolledAffixes(item) == 0 ? Localize("Nenhum bônus pode sair neste item.") : null;
    }

    private string? FindValueRejection(ItemInstance item)
    {
        var hasVariableAffix = MeasureAffixes(item)
            .Any(measured => measured is { Range: not null, Bounds.HasSpread: true });
        return hasVariableAffix ? null : Localize("Nenhum bônus deste item tem faixa para sortear.");
    }

    private ItemInstance RerollAffixes(ItemInstance item)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var rarity = catalog.GetRarity(item.RarityId);
        var affixCount = rarity.AffixCount + (item.IsSealed ? 1 : 0);
        var anchoredRolls = ListAffixes(item).Where(roll => roll.Stat == item.AnchoredStat).ToList();
        var excludedStats = anchoredRolls.Select(roll => roll.Stat).ToHashSet();
        var rolledAffixes = lootGenerator.RollAffixes(
            definition,
            rarity,
            item.ItemLevel,
            affixCount - anchoredRolls.Count,
            excludedStats,
            catalog.SlotAffinities.Guarantees(rarity));
        List<StatRoll> rerolledStats = [.. item.Stats.Take(CountImplicits(item)), .. anchoredRolls, .. rolledAffixes];
        return item with { Stats = rerolledStats, AnchoredStat = null };
    }

    private ItemInstance RerollValues(ItemInstance item)
    {
        var implicitCount = CountImplicits(item);
        var rarity = catalog.GetRarity(item.RarityId);
        var rerolledStats = _measurer.Measure(item)
            .Select((measured, statIndex) => statIndex < implicitCount || measured.Range is null
                ? measured.Roll
                : lootGenerator.RollStat(measured.Range, rarity, item.ItemLevel))
            .ToList();
        return item with { Stats = rerolledStats };
    }
}

public sealed record StatRangePreview(StatType Stat, StatBounds Bounds);
