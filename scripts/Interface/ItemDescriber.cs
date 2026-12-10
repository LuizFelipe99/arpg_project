using ArpgBase.Core;
using ArpgBase.Items;

namespace ArpgBase.Interface;

public sealed class ItemDescriber(GameCatalog catalog)
{
    private const string MutedColorHex = "9c95a8";
    private const string GainColorHex = "7fe08a";
    private const string LossColorHex = "ff7a6b";

    public string Describe(ItemInstance item)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var rarity = catalog.GetRarity(item.RarityId);
        var statLines = string.Join("\n", item.Stats.Select(StatFormatter.Describe));
        return $"[font_size=16][color=#{rarity.ColorHex}]{definition.Name}[/color][/font_size]\n"
            + $"[color=#{MutedColorHex}]{rarity.Name} • nível {item.ItemLevel}[/color]\n"
            + $"{DescribeClass(definition)}{DescribeWeapon(definition)}\n{statLines}";
    }

    public string DescribeDifference(ItemInstance item, IReadOnlyCollection<ItemInstance> replacedItems)
    {
        var replacedStats = replacedItems.SelectMany(replaced => replaced.Stats)
            .Select(roll => roll with { Value = -roll.Value });
        var differenceLines = item.Stats
            .Concat(replacedStats)
            .GroupBy(roll => roll.Stat)
            .Select(group => new StatRoll(group.Key, group.Sum(roll => roll.Value)))
            .Where(roll => Math.Abs(roll.Value) > 0.0005f)
            .OrderByDescending(roll => roll.Value > 0f)
            .Select(DescribeChange);
        return $"\n\n[color=#{MutedColorHex}]Ao equipar:[/color]\n{string.Join("\n", differenceLines)}";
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
