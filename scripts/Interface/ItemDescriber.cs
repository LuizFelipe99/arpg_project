using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;

namespace ArpgBase.Interface;

public sealed class ItemDescriber(GameCatalog catalog)
{
    private const string MutedColorHex = "9c95a8";
    private const string GainColorHex = "7fe08a";
    private const string LossColorHex = "ff7a6b";

    private readonly ItemStatMeasurer _measurer = new(catalog);

    public string Describe(ItemInstance item, bool showsRanges)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var rarity = catalog.GetRarity(item.RarityId);
        var measuredStats = _measurer.Measure(item);
        var statLines = measuredStats.Select(measured => StatLineDescriber.Describe(measured, showsRanges));
        return $"[font_size=16][color=#{rarity.ColorHex}]{definition.Name}[/color][/font_size]\n"
            + $"[color=#{MutedColorHex}]{rarity.Name} • nível {item.ItemLevel}[/color]\n"
            + $"{DescribeQuality(measuredStats)}{DescribeClass(definition)}{DescribeWeapon(definition)}\n"
            + string.Join("\n", statLines);
    }

    public string DescribeDifference(
        ItemInstance item,
        IReadOnlyCollection<ItemInstance> replacedItems,
        CharacterClass characterClass)
    {
        var replacedStats = replacedItems.SelectMany(replaced => replaced.AllStats)
            .Select(roll => roll with { Value = -roll.Value });
        var differenceLines = item.AllStats
            .Concat(replacedStats)
            .Where(roll => characterClass.BenefitsFrom(roll.Stat))
            .GroupBy(roll => roll.Stat)
            .Select(group => new StatRoll(group.Key, group.Sum(roll => roll.Value)))
            .Where(roll => Math.Abs(roll.Value) > 0.0005f)
            .OrderByDescending(roll => roll.Value > 0f)
            .Select(DescribeChange);
        return $"\n\n[color=#{MutedColorHex}]Ao equipar:[/color]\n{string.Join("\n", differenceLines)}";
    }

    private static string DescribeQuality(IReadOnlyList<MeasuredStat> measuredStats)
    {
        return ItemStatMeasurer.CalculateItemQuality(measuredStats) is { } quality
            ? $"[color=#{MutedColorHex}]Qualidade {MathF.Round(quality * 100f):0}%[/color]\n"
            : string.Empty;
    }

    private static string DescribeChange(StatRoll roll)
    {
        var colorHex = roll.Value > 0f ? GainColorHex : LossColorHex;
        return $"[color=#{colorHex}]{StatFormatter.Describe(roll)}[/color]";
    }

    private string DescribeClass(ItemDefinition definition)
    {
        return definition.ClassId is null
            ? string.Empty
            : $"[color=#{MutedColorHex}]Só para {catalog.GetClassOrDefault(definition.ClassId).Name}[/color]\n";
    }

    private string DescribeWeapon(ItemDefinition definition)
    {
        if (definition.Element is not { } weaponElement)
        {
            return string.Empty;
        }

        var element = catalog.GetElement(weaponElement);
        var hands = definition.IsTwoHanded ? "2 mãos" : "1 mão";
        return $"[color=#{element.ColorHex}]{element.Name}[/color] • {hands}\n";
    }
}
