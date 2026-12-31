using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using ArpgBase.Mobile;
using ArpgBase.Players;

namespace ArpgBase.Interface;

public sealed class ItemDescriber(GameCatalog catalog, Character character)
{
    private const string MutedColorHex = InterfacePalette.MutedHex;
    private const string GainColorHex = "7fe08a";
    private const string LossColorHex = "ff7a6b";
    private const string AnchorColorHex = "7fa8e0";
    private const string LoreColorHex = "c9ad7f";
    private const string ImplicitDivider = "────────";
    private const string SetColorHex = "4fd1b5";

    private readonly ItemStatMeasurer _measurer = new(catalog);

    public string Describe(ItemInstance item, bool showsRanges)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var rarity = catalog.GetRarity(item.RarityId);
        if (item.IsUnidentified)
        {
            return DescribeUnidentified(item, definition, rarity);
        }

        var measuredStats = _measurer.Measure(item);
        return DescribeTitle(item, definition, rarity)
            + DescribeRarity(rarity)
            + DescribeFocus(definition)
            + DescribeAffinity(definition, showsRanges)
            + DescribeBuild(definition)
            + $"{DescribeQuality(measuredStats)}{DescribeHighestTier(item, measuredStats)}{DescribeClass(definition)}{DescribeWeapon(definition)}\n"
            + DescribeStats(measuredStats, showsRanges)
            + DescribeUniqueEffect(definition)
            + DescribeSet(definition)
            + DescribeSockets(item)
            + DescribeAnchor(item);
    }

    private static string DescribeStats(IReadOnlyList<MeasuredStat> measuredStats, bool showsRanges)
    {
        var implicitLines = DescribeLines(measuredStats.Where(measured => measured.IsImplicit), showsRanges);
        var affixLines = DescribeLines(measuredStats.Where(measured => !measured.IsImplicit), showsRanges);
        var hasBoth = implicitLines.Length > 0 && affixLines.Length > 0;
        return implicitLines + (hasBoth ? $"\n[color=#{MutedColorHex}]{ImplicitDivider}[/color]\n" : string.Empty) + affixLines;
    }

    private static string DescribeLines(IEnumerable<MeasuredStat> measuredStats, bool showsRanges)
    {
        return string.Join("\n", measuredStats.Select(measured => StatLineDescriber.Describe(measured, showsRanges)));
    }

    private static string DescribeTitle(ItemInstance item, ItemDefinition definition, RarityDefinition rarity)
    {
        return Localize($"[font_size=16][color=#{rarity.ColorHex}]{definition.Name}[/color][/font_size]\n"
            + $"[color=#{MutedColorHex}]{rarity.Name} • nível {item.ItemLevel}[/color]\n");
    }

    private string DescribeUnidentified(ItemInstance item, ItemDefinition definition, RarityDefinition rarity)
    {
        return DescribeTitle(item, definition, rarity)
            + DescribeClass(definition)
            + DescribeWeapon(definition)
            + $"\n[color=#{LossColorHex}]{Localize("Não identificado")}[/color]\n[color=#{MutedColorHex}]"
            + (MobilePlatform.IsActive
                ? Localize("Os atributos só aparecem ao identificar.\nNa mochila: toque de novo para identificar.")
                : Localize("Os atributos só aparecem ao identificar.\nNa mochila: botão direito identifica."))
            + "[/color]";
    }

    private static string DescribeAnchor(ItemInstance item)
    {
        return item.AnchoredStat is { } anchoredStat
            ? Localize($"\n\n[color=#{AnchorColorHex}]Âncora:[/color] {StatFormatter.GetLabel(anchoredStat)} fica no próximo Caos")
            : string.Empty;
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
        return Localize($"\n\n[color=#{MutedColorHex}]Ao equipar:[/color]\n{string.Join("\n", differenceLines)}");
    }

    private string DescribeSet(ItemDefinition definition)
    {
        if (definition.Build is not { } build)
        {
            return string.Empty;
        }

        var equippedCount = character.EquippedSets.CountPieces(build);
        var tierLines = build.Tiers.Select(tier => DescribeTier(tier, equippedCount));
        return Localize($"\n\n[color=#{SetColorHex}]Conjunto {build.Suffix}[/color] [color=#{MutedColorHex}]({equippedCount} equipadas)[/color]\n")
            + string.Join("\n", tierLines);
    }

    private static string DescribeTier(SetTier tier, int equippedCount)
    {
        var colorHex = equippedCount >= tier.Pieces ? GainColorHex : MutedColorHex;
        var effects = tier.Stats.Select(StatFormatter.Describe).Append(tier.Description).Where(text => text.Length > 0);
        return Localize($"[color=#{colorHex}]{tier.Pieces} peças: {string.Join(". ", effects)}[/color]");
    }

    private string DescribeUniqueEffect(ItemDefinition definition)
    {
        if (definition.Unique is not { } unique)
        {
            return string.Empty;
        }

        var bossName = catalog.GetEnemy(unique.BossEnemyId).Name;
        var effectLines = unique.Effects.Select(effect => DescribeEffect(effect, unique.IsHeroic));
        var powerLines = unique.GrantedPowers.Select(DescribePower);
        return $"\n\n{string.Join("\n", effectLines.Concat(powerLines))}"
            + Localize($"\n[color=#{MutedColorHex}]Exclusivo de {bossName}[/color]"
                + $"\n\n[color=#{LoreColorHex}]“{unique.Lore}”[/color]");
    }

    private string DescribeEffect(UniqueEffect effect, bool isHeroic)
    {
        return isHeroic
            ? Localize($"[color=#{catalog.HeroicRarity.ColorHex}]Efeito heroico:[/color] {effect.Description}")
            : Localize($"[color=#{catalog.UniqueRarity.ColorHex}]Efeito único:[/color] {effect.Description}");
    }

    private string DescribePower(UniquePower power)
    {
        var definition = catalog.GetItemPower(power.Kind);
        return $"[color=#{definition.ColorHex}]{definition.Name}:[/color] {definition.Describe(power.Value)}";
    }

    private string DescribeSockets(ItemInstance item)
    {
        if (item.SocketCount == 0 && !item.IsSealed)
        {
            return string.Empty;
        }

        var gemLines = item.SocketedGems.Select(gem => catalog.FindGem(gem.GemId) is { } definition
            ? Localize($"[color=#{definition.ColorHex}]Gema {definition.Name}:[/color] {StatFormatter.Describe(gem.Roll)}")
            : Localize($"Gema: {StatFormatter.Describe(gem.Roll)}"));
        var emptyLines = Enumerable.Repeat($"[color=#{MutedColorHex}]{Localize("Encaixe vazio")}[/color]", item.FreeSocketCount);
        var sealedLine = item.IsSealed ? $"\n[color=#{MutedColorHex}]{Localize("Selado: já trocou um encaixe por um bônus")}[/color]" : string.Empty;
        var socketLines = gemLines.Concat(emptyLines).ToList();
        var socketPart = socketLines.Count == 0 ? string.Empty : $"\n\n{string.Join("\n", socketLines)}";
        return socketPart + sealedLine;
    }

    private static string DescribeQuality(IReadOnlyList<MeasuredStat> measuredStats)
    {
        return ItemStatMeasurer.CalculateItemQuality(measuredStats) is { } quality
            ? Localize($"[color=#{MutedColorHex}]Qualidade {MathF.Round(quality * 100f):0}%[/color]\n")
            : string.Empty;
    }

    private string DescribeHighestTier(ItemInstance item, IReadOnlyList<MeasuredStat> measuredStats)
    {
        if (measuredStats.All(measured => measured.Tier is null))
        {
            return string.Empty;
        }

        var highestTier = catalog.AffixTiers.FindHighest(item.ItemLevel);
        return Localize($"[color=#{MutedColorHex}]Tier máximo neste nível:[/color] [color=#{highestTier.ColorHex}]{highestTier.Label}[/color]\n");
    }

    private static string DescribeChange(StatRoll roll)
    {
        var colorHex = roll.Value > 0f ? GainColorHex : LossColorHex;
        return $"[color=#{colorHex}]{StatFormatter.Describe(roll)}[/color]";
    }

    private static string DescribeRarity(RarityDefinition rarity)
    {
        return rarity.Description is null
            ? string.Empty
            : $"[color=#{rarity.ColorHex}]{rarity.Description}[/color]\n";
    }

    private static string DescribeFocus(ItemDefinition definition)
    {
        return definition.Focus is null ? string.Empty : $"[color=#{MutedColorHex}]{definition.Focus}[/color]\n";
    }

    private string DescribeAffinity(ItemDefinition definition, bool showsDetails)
    {
        var affinity = catalog.SlotAffinities.Get(definition.Slot);
        return showsDetails
            ? Localize($"[color=#{MutedColorHex}]Afinidade {affinity.Name}: {affinity.Description}[/color]\n")
            : Localize($"[color=#{MutedColorHex}]Afinidade {affinity.Name}[/color]\n");
    }

    private string DescribeBuild(ItemDefinition definition)
    {
        return definition.Build is { } build
            ? Localize($"[color=#{catalog.GetElement(build.Element).ColorHex}]Build {build.Name}:[/color] {build.Description}\n")
            : string.Empty;
    }

    private string DescribeClass(ItemDefinition definition)
    {
        return definition.ClassId is null
            ? string.Empty
            : Localize($"[color=#{MutedColorHex}]Só para {catalog.GetFamily(catalog.GetClassOrDefault(definition.ClassId)).Name}[/color]\n");
    }

    private string DescribeWeapon(ItemDefinition definition)
    {
        if (definition.Element is not { } weaponElement)
        {
            return string.Empty;
        }

        var element = catalog.GetElement(weaponElement);
        var hands = definition.IsTwoHanded ? Localize("2 mãos") : Localize("1 mão");
        return $"[color=#{element.ColorHex}]{element.Name}[/color] • {hands}\n";
    }
}
