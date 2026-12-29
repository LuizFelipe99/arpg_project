using ArpgBase.Core;
using ArpgBase.Items;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class AffixTierTests
{
    private const int Samples = 400;

    private static readonly GameCatalog Catalog = new();

    [Theory]
    [InlineData(1, 1)]
    [InlineData(10, 1)]
    [InlineData(14, 1)]
    [InlineData(15, 2)]
    [InlineData(30, 3)]
    [InlineData(45, 4)]
    [InlineData(59, 4)]
    [InlineData(60, 5)]
    [InlineData(100, 5)]
    public void TheItemLevelLimitsTheTier(int itemLevel, int highestTier)
    {
        var tiers = CreateItems(itemLevel, "legendary").SelectMany(ListTiers).ToList();

        Assert.Equal(highestTier, Catalog.AffixTiers.FindHighest(itemLevel).Number);
        Assert.Equal(highestTier, tiers.Max());
        Assert.Equal(1, tiers.Min());
    }

    [Theory]
    [InlineData("chaos")]
    [InlineData("perfection")]
    [InlineData("ascension")]
    public void CraftingALowLevelItemNeverPassesItsTier(string essenceId)
    {
        const int lowLevel = 10;
        var crafter = new EssenceCrafter(Catalog, new LootGenerator(Catalog, new Random(3)), Catalog.Classes[0]);
        var essence = Catalog.GetEssence(essenceId);
        var craftedItems = CreateItems(lowLevel, "rare")
            .Where(item => crafter.FindRejection(item, essence) is null)
            .Select(item => crafter.Apply(item, essence)!)
            .ToList();

        Assert.True(craftedItems.Count > 0);
        Assert.All(craftedItems.SelectMany(ListTiers), tier => Assert.Equal(1, tier));
    }

    [Fact]
    public void AHigherTierIsAlwaysBetterOnTheSameLevel()
    {
        var tiers = Enumerable.Range(0, 101).Select(percent => Catalog.AffixTiers.Find(60, percent / 100f).Number).ToList();

        Assert.Equal(tiers.Order().ToList(), tiers);
        Assert.Equal(5, tiers.Distinct().Count());
    }

    [Fact]
    public void HigherTiersAreRarer()
    {
        var counts = CreateItems(60, "legendary").SelectMany(ListTiers).CountBy(tier => tier).ToDictionary();

        Assert.True(counts[1] > counts[3]);
        Assert.True(counts[3] > counts[5]);
    }

    [Fact]
    public void AProfaneItemOnlyRollsTheHighestTier()
    {
        Assert.All(CreateItems(60, "profane").SelectMany(ListWideTiers), tier => Assert.Equal(5, tier));
    }

    [Fact]
    public void EveryPercentageBonusIsWeakerOnALowLevelItem()
    {
        var rarity = Catalog.GetRarity("legendary");
        var percentageRanges = Catalog.Affixes
            .Select(affix => affix.Range)
            .Where(range => !range.ScalesWithLevel && range.Maximum > range.Minimum && range.Maximum < 2f);

        Assert.All(percentageRanges, range => Assert.True(
            StatScaling.CalculateBounds(range, rarity, 10).Maximum < StatScaling.CalculateBounds(range, rarity, 60).Maximum,
            range.Stat.ToString()));
    }

    [Fact]
    public void AGemIsWeakerInsideALowLevelItem()
    {
        var socketer = new GemSocketer(Catalog);
        var lowItem = CreateItems(10, "rare")[0];
        var highItem = CreateItems(60, "rare")[0];

        Assert.All(Catalog.Gems, gem => Assert.True(
            socketer.CalculateRoll(lowItem, gem).Value < socketer.CalculateRoll(highItem, gem).Value, gem.Id));
    }

    private static List<ItemInstance> CreateItems(int itemLevel, string rarityId)
    {
        var lootGenerator = new LootGenerator(Catalog, new Random(itemLevel));
        var rarity = Catalog.GetRarity(rarityId);
        return Enumerable.Range(0, Samples).Select(_ => lootGenerator.GenerateWithRarity(itemLevel, rarity)).ToList();
    }

    private static IEnumerable<int> ListTiers(ItemInstance item)
    {
        return new ItemStatMeasurer(Catalog).Measure(item).Select(measured => measured.Tier).OfType<AffixTier>().Select(tier => tier.Number);
    }

    private static IEnumerable<int> ListWideTiers(ItemInstance item)
    {
        return new ItemStatMeasurer(Catalog).Measure(item)
            .Where(measured => measured.Range is { Maximum: < 1f })
            .Select(measured => measured.Tier)
            .OfType<AffixTier>()
            .Select(tier => tier.Number);
    }
}
