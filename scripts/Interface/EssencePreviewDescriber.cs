using ArpgBase.Core;
using ArpgBase.Items;

namespace ArpgBase.Interface;

public sealed class EssencePreviewDescriber(GameCatalog catalog, EssenceCrafter crafter)
{
    private const string MutedColorHex = "9c95a8";
    private const string ChangeColorHex = "ffb35c";
    private const string RangeColorHex = "9c95a8";

    private readonly ItemStatMeasurer _measurer = new(catalog);

    public string Describe(ItemInstance item, EssenceDefinition essence, long goldCost)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var rarity = catalog.GetRarity(item.RarityId);
        var baseStat = StatLineDescriber.Describe(_measurer.Measure(item)[0], true);
        var header = $"[color=#{essence.ColorHex}]{essence.Name}[/color] em "
            + $"[color=#{rarity.ColorHex}]{definition.Name}[/color]\n"
            + $"[color=#{MutedColorHex}]Custo: 1 essência e {goldCost:N0} ouro[/color]\n\n";
        var keptPart = $"[color=#{MutedColorHex}]Não muda:[/color] {baseStat}, "
            + $"raridade {rarity.Name} e nível {item.ItemLevel}";
        return essence.Effect switch
        {
            EssenceEffect.RerollAffixes => header + DescribeAffixReroll(item, keptPart),
            EssenceEffect.RerollValues => header + DescribeValueReroll(item, keptPart),
            EssenceEffect.OpenSocket => header + DescribeOpening(item, keptPart),
            EssenceEffect.SealSocket => header + DescribeSeal(item, keptPart),
            _ => header
        };
    }

    private string DescribeAffixReroll(ItemInstance item, string keptPart)
    {
        var possibleLines = crafter.ListPossibleAffixes(item)
            .Select(preview => $"{StatFormatter.GetLabel(preview.Stat)} "
                + $"[color=#{RangeColorHex}]{StatFormatter.DescribeRange(preview.Stat, preview.Bounds)}[/color]");
        return $"[color=#{ChangeColorHex}]Muda:[/color] os {crafter.CountRolledAffixes(item)} bônus, "
            + "inclusive quais são\n"
            + $"{keptPart}\n\n"
            + $"[color=#{MutedColorHex}]Bônus atuais:[/color]\n{DescribeCurrentAffixes(item)}\n\n"
            + $"[color=#{MutedColorHex}]Podem sair, sem repetir:[/color]\n{string.Join("\n", possibleLines)}";
    }

    private string DescribeOpening(ItemInstance item, string keptPart)
    {
        var maximumSockets = catalog.GetRarity(item.RarityId).MaximumSockets;
        return $"[color=#{ChangeColorHex}]Muda:[/color] encaixes {item.SocketCount} → {item.SocketCount + 1} "
            + $"(máximo {maximumSockets})\n"
            + $"{keptPart} e todos os bônus";
    }

    private string DescribeSeal(ItemInstance item, string keptPart)
    {
        var possibleLines = crafter.ListSealAffixes(item)
            .Select(preview => $"{StatFormatter.GetLabel(preview.Stat)} "
                + $"[color=#{RangeColorHex}]{StatFormatter.DescribeRange(preview.Stat, preview.Bounds)}[/color]");
        return $"[color=#{ChangeColorHex}]Muda:[/color] fecha 1 encaixe vazio ({item.SocketCount} → "
            + $"{item.SocketCount - 1}) e ganha 1 bônus novo. Só uma vez por item.\n"
            + $"{keptPart} e os bônus atuais\n\n"
            + $"[color=#{MutedColorHex}]Pode sair, sem repetir:[/color]\n{string.Join("\n", possibleLines)}";
    }

    private string DescribeValueReroll(ItemInstance item, string keptPart)
    {
        return $"[color=#{ChangeColorHex}]Muda:[/color] só os valores, dentro de cada faixa\n"
            + $"{keptPart} e quais são os bônus\n\n"
            + $"[color=#{MutedColorHex}]Bônus e faixas:[/color]\n{DescribeCurrentAffixes(item)}";
    }

    private string DescribeCurrentAffixes(ItemInstance item)
    {
        var affixLines = crafter.MeasureAffixes(item).Select(measured => StatLineDescriber.Describe(measured, true));
        return string.Join("\n", affixLines);
    }
}
