using ArpgBase.Core;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface.Workbench;

public sealed record CraftOutcomes(string Title, IReadOnlyList<string> Lines);

public sealed class CraftForecast(GameCatalog catalog, EssenceCrafter crafter, GemSocketer socketer)
{
    private static string EmptySocketText => Localize("Encaixe vazio");

    public IReadOnlyList<CraftRowContent> ListAffixes(ItemInstance item, EssenceDefinition? essence, StatType? chosenStat)
    {
        var choosableStats = essence is null
            ? []
            : crafter.ListChoosableAffixes(item, essence).Select(roll => roll.Stat).ToHashSet();
        return crafter.MeasureAffixes(item)
            .Select(measured => CreateAffixRow(item, measured, essence, chosenStat) with
            {
                ChoosableStat = choosableStats.Contains(measured.Roll.Stat) ? measured.Roll.Stat : null,
                IsChosen = choosableStats.Contains(measured.Roll.Stat) && measured.Roll.Stat == chosenStat
            })
            .ToList();
    }

    public IReadOnlyList<CraftRowContent> ListAffixResults(
        ItemInstance previousItem, ItemInstance item, EssenceDefinition? essence, StatType? chosenStat)
    {
        return ListAffixes(item, essence, chosenStat)
            .Zip(crafter.ListAffixes(item), (row, roll) => (Row: row, Roll: roll, PreviousRoll: FindAffix(previousItem, roll.Stat)))
            .OrderBy(result => result.PreviousRoll is not null)
            .Select(result => MarkResult(result.Row, result.Roll, result.PreviousRoll))
            .ToList();
    }

    public IReadOnlyList<string> ListLostAffixes(ItemInstance previousItem, ItemInstance item)
    {
        return crafter.ListAffixes(previousItem)
            .Where(roll => FindAffix(item, roll.Stat) is null)
            .Select(StatFormatter.Describe)
            .ToList();
    }

    public IReadOnlyList<CraftRowContent> ListSockets(ItemInstance item, EssenceDefinition? essence, GemDefinition? gem)
    {
        var effect = essence is not null && crafter.FindRejection(item, essence) is null ? essence.Effect : (EssenceEffect?)null;
        var rows = item.SocketedGems.Select(CreateGemRow).ToList();
        for (var freeIndex = 0; freeIndex < item.FreeSocketCount; freeIndex++)
        {
            var isFilling = gem is not null && freeIndex == 0;
            var isSealing = effect == EssenceEffect.SealSocket && freeIndex == item.FreeSocketCount - 1;
            rows.Add(isFilling ? CreateIncomingGemRow(item, gem!) : CreateEmptySocketRow(isSealing));
        }

        if (effect == EssenceEffect.OpenSocket)
        {
            rows.Add(new CraftRowContent(Localize("Encaixe novo")) { Tag = Localize("abre"), TagColor = WorkbenchStyle.GainColor });
        }

        return rows;
    }

    public CraftOutcomes? FindOutcomes(ItemInstance item, EssenceDefinition essence)
    {
        if (crafter.FindRejection(item, essence) is not null)
        {
            return null;
        }

        return essence.Effect switch
        {
            EssenceEffect.RerollAffixes => CreateOutcomes(item, FindRerollTitle(item), ListRerollPossibilities(item)),
            EssenceEffect.MutateAffix => CreateOutcomes(item, Localize("Um destes entra no lugar"), crafter.ListMutationAffixes(item)),
            EssenceEffect.SealSocket => CreateOutcomes(item, Localize("Um destes entra no item"), crafter.ListSealAffixes(item)),
            EssenceEffect.AscendRarity => FindAscensionOutcomes(item),
            EssenceEffect.BindSet => CreateSetOutcomes(item),
            _ => null
        };
    }

    public string Explain(ItemInstance item, EssenceDefinition essence)
    {
        if (essence.Effect != EssenceEffect.AscendRarity || crafter.FindAscendedRarity(item) is not { } ascendedRarity)
        {
            return essence.Description;
        }

        return Localize($"Sobe de {catalog.GetRarity(item.RarityId).Name} para {ascendedRarity.Name}. Os bônus atuais ficam iguais "
            + $"e entram mais {crafter.CountAscensionAffixes(item, ascendedRarity)}.");
    }

    private CraftOutcomes? FindAscensionOutcomes(ItemInstance item)
    {
        if (crafter.FindAscendedRarity(item) is not { } ascendedRarity)
        {
            return null;
        }

        var addedCount = crafter.CountAscensionAffixes(item, ascendedRarity);
        return addedCount == 0 ? null : CreateOutcomes(item, Localize($"Entram mais {addedCount} destes"), crafter.ListNewAffixes(item, ascendedRarity));
    }

    private IEnumerable<StatRangePreview> ListRerollPossibilities(ItemInstance item)
    {
        return crafter.ListPossibleAffixes(item).Where(preview => preview.Stat != item.AnchoredStat);
    }

    private CraftOutcomes CreateSetOutcomes(ItemInstance item)
    {
        var setNames = crafter.ListSetVersions(item).Select(definition => definition.Name).ToList();
        return new CraftOutcomes(Localize("O item vira um destes"), setNames);
    }

    private string FindRerollTitle(ItemInstance item)
    {
        return catalog.SlotAffinities.Guarantees(catalog.GetRarity(item.RarityId))
            ? Localize("Bônus que podem entrar (ao menos um com ★)")
            : Localize("Bônus que podem entrar");
    }

    private CraftOutcomes CreateOutcomes(ItemInstance item, string title, IEnumerable<StatRangePreview> possibilities)
    {
        var affinity = catalog.SlotAffinities.Get(catalog.GetItem(item.DefinitionId).Slot);
        var lines = possibilities
            .OrderByDescending(preview => affinity.Includes(preview.Stat))
            .Select(preview => affinity.Includes(preview.Stat) ? $"★ {DescribePossibility(preview)}" : DescribePossibility(preview))
            .ToList();
        return new CraftOutcomes(title, lines);
    }

    private static string DescribePossibility(StatRangePreview preview)
    {
        var value = preview.Bounds.HasSpread
            ? StatFormatter.DescribeRange(preview.Stat, preview.Bounds)
            : StatFormatter.DescribeBonus(preview.Stat, preview.Bounds.Maximum);
        return $"{StatFormatter.GetLabel(preview.Stat)}  {value}";
    }

    private static CraftRowContent CreateAffixRow(
        ItemInstance item, MeasuredStat measured, EssenceDefinition? essence, StatType? chosenStat)
    {
        var (tag, tagColor) = DescribeFate(item, measured, essence, chosenStat);
        var row = new CraftRowContent(StatFormatter.Describe(measured.Roll)) { Tag = tag, TagColor = tagColor };
        if (measured.Bounds is not { HasSpread: true } bounds)
        {
            return row;
        }

        return row with
        {
            Caption = DescribeTier(measured.Tier) + Localize($"faixa {StatFormatter.DescribeRange(measured.Roll.Stat, bounds)}"),
            Quality = bounds.MeasureQuality(measured.Roll.Value)
        };
    }

    private static string DescribeTier(AffixTier? tier) => tier is null ? string.Empty : $"{tier.Label}  •  ";

    private static (string Tag, Color Color) DescribeFate(
        ItemInstance item, MeasuredStat measured, EssenceDefinition? essence, StatType? chosenStat)
    {
        var isAnchored = item.AnchoredStat == measured.Roll.Stat;
        var isChosen = chosenStat == measured.Roll.Stat;
        return essence?.Effect switch
        {
            EssenceEffect.RerollAffixes when !isAnchored => (Localize("sai"), WorkbenchStyle.ChangeColor),
            EssenceEffect.RerollValues when measured.Bounds is { HasSpread: true } => (Localize("novo valor"), WorkbenchStyle.ChangeColor),
            EssenceEffect.AnchorAffix when isChosen => (Localize("ancorar"), WorkbenchStyle.AnchorColor),
            EssenceEffect.MutateAffix when isChosen => (Localize("sai"), WorkbenchStyle.ChangeColor),
            _ when isAnchored => (Localize("ancorado"), WorkbenchStyle.AnchorColor),
            null => (string.Empty, WorkbenchStyle.MutedColor),
            _ => (Localize("fica"), WorkbenchStyle.MutedColor)
        };
    }

    private static CraftRowContent MarkResult(CraftRowContent row, StatRoll roll, StatRoll? previousRoll)
    {
        if (previousRoll is null)
        {
            return row with { Tag = Localize("novo"), TagColor = WorkbenchStyle.GainColor };
        }

        var difference = roll.Value - previousRoll.Value;
        if (Mathf.IsZeroApprox(difference))
        {
            return row with { Tag = Localize("igual"), TagColor = WorkbenchStyle.MutedColor };
        }

        return row with
        {
            Tag = Localize($"antes {StatFormatter.DescribeBonus(previousRoll.Stat, previousRoll.Value)}"),
            TagColor = difference > 0f ? WorkbenchStyle.GainColor : WorkbenchStyle.LossColor
        };
    }

    private StatRoll? FindAffix(ItemInstance item, StatType stat)
    {
        return crafter.ListAffixes(item).FirstOrDefault(roll => roll.Stat == stat);
    }

    private CraftRowContent CreateGemRow(SocketedGem socketedGem)
    {
        var gem = catalog.FindGem(socketedGem.GemId);
        return new CraftRowContent(StatFormatter.Describe(socketedGem.Roll)) { Caption = gem?.Name ?? Localize("Gema"), IconPath = gem?.IconPath };
    }

    private CraftRowContent CreateIncomingGemRow(ItemInstance item, GemDefinition gem)
    {
        return new CraftRowContent(StatFormatter.Describe(socketer.CalculateRoll(item, gem)))
        {
            Caption = gem.Name,
            IconPath = gem.IconPath,
            Tag = Localize("entra"),
            TagColor = WorkbenchStyle.GainColor
        };
    }

    private static CraftRowContent CreateEmptySocketRow(bool isSealing)
    {
        return new CraftRowContent(EmptySocketText)
        {
            TextColor = WorkbenchStyle.MutedColor,
            Tag = isSealing ? Localize("fecha") : string.Empty,
            TagColor = WorkbenchStyle.ChangeColor
        };
    }
}
