using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class ClassBaseTests
{
    private const int Samples = 60;
    private const int Level = 60;
    private const int MinimumStatVariety = 6;

    private static readonly GameCatalog Catalog = new();
    private static readonly List<ItemDefinition> ClassBases = Catalog.Items.Where(item => item.FamilyId is not null).ToList();

    [Theory]
    [InlineData("warrior", 8)]
    [InlineData("mage", 8)]
    [InlineData("archer", 7)]
    public void EveryFamilyHasOneBaseForEachPieceItWears(string familyId, int pieceCount)
    {
        var slots = ClassBases.Where(item => item.FamilyId == familyId).Select(item => item.Slot).ToList();

        Assert.Equal(pieceCount, slots.Count);
        Assert.Equal(pieceCount, slots.Distinct().Count());
    }

    [Fact]
    public void EveryItemIsBornWithItsImplicits()
    {
        var lootGenerator = new LootGenerator(Catalog, new Random(4));

        foreach (var definition in Catalog.Items)
        {
            foreach (var rarity in Catalog.Rarities)
            {
                var item = lootGenerator.Create(definition, rarity, Level);
                Assert.Equal(
                    definition.ImplicitStats.Select(range => range.Stat).ToList(),
                    item.Stats.Take(definition.ImplicitCount).Select(roll => roll.Stat).ToList());
                Assert.Equal(definition.ImplicitCount + rarity.AffixCount, item.Stats.Count);
                Assert.Equal(item.Stats.Count, item.Stats.Select(roll => roll.Stat).Distinct().Count());
            }
        }
    }

    [Theory]
    [InlineData("chaos")]
    [InlineData("perfection")]
    [InlineData("mutation")]
    [InlineData("ascension")]
    public void CraftingNeverChangesTheImplicits(string essenceId)
    {
        var lootGenerator = new LootGenerator(Catalog, new Random(6));
        var crafter = new EssenceCrafter(Catalog, lootGenerator, Catalog.Classes[0]);
        var essence = Catalog.GetEssence(essenceId);

        foreach (var definition in ClassBases)
        {
            var item = lootGenerator.Create(definition, Catalog.GetRarity("rare"), Level);
            var chosenStat = essence.RequiresAffixChoice ? item.Stats[^1].Stat : (StatType?)null;
            var crafted = crafter.Apply(item, essence, chosenStat)!;

            Assert.Equal(item.Stats.Take(2).ToList(), crafted.Stats.Take(2).ToList());
            Assert.DoesNotContain(
                crafter.ListChoosableAffixes(item, Catalog.GetEssence("anchor")), roll => definition.HasImplicit(roll.Stat));
        }
    }

    [Fact]
    public void AClassBaseRollsTheSameBonusesAsACommonBase()
    {
        var lootGenerator = new LootGenerator(Catalog, new Random(8));
        var rarity = Catalog.GetRarity("profane");

        foreach (var definition in ClassBases)
        {
            var commonBase = Catalog.Items.First(item => item.Slot == definition.Slot && item.FamilyId is null && !item.IsExclusive);
            var expectedStats = ListStats(lootGenerator, commonBase with { BaseStat = definition.BaseStat, SecondBaseStat = definition.SecondBaseStat }, rarity);
            var stats = ListStats(lootGenerator, definition, rarity);

            Assert.Equal(expectedStats, stats);
            Assert.True(stats.Count >= MinimumStatVariety, definition.Id);
        }
    }

    [Fact]
    public void BossUniquesStayWithTheirClass()
    {
        var uniques = Catalog.Items.Where(item => item.IsUnique).ToList();

        Assert.True(uniques.Count > 0);
        Assert.All(uniques, unique => Assert.All(
            Catalog.Classes,
            characterClass => Assert.Equal(
                Catalog.IsSameFamily(unique.ClassId, characterClass),
                new Character(new() { ClassId = characterClass.Id }, Catalog).CanUse(unique))));
        Assert.All(uniques, unique => Assert.True(unique.ClassId is not null, unique.Id));
    }

    [Fact]
    public void EveryClassBaseDrops()
    {
        var lootGenerator = new LootGenerator(Catalog, new Random(2));
        var droppedIds = Enumerable.Range(0, Samples * 100)
            .Select(_ => lootGenerator.GenerateWithRarity(1, Catalog.Rarities[0]).DefinitionId)
            .ToHashSet();

        Assert.All(ClassBases, definition => Assert.True(droppedIds.Contains(definition.Id), definition.Id));
    }

    [Fact]
    public void EveryClassCanWearAnyClassBaseButRewardsFavorItsOwn()
    {
        foreach (var characterClass in Catalog.Classes)
        {
            var character = new Character(new() { ClassId = characterClass.Id }, Catalog);
            Assert.All(ClassBases, definition => Assert.True(character.CanUse(definition), definition.Id));
            Assert.All(ClassBases.Where(character.Suits), definition => Assert.Equal(characterClass.FamilyId, definition.FamilyId));
        }
    }

    private static List<StatType> ListStats(LootGenerator lootGenerator, ItemDefinition definition, RarityDefinition rarity)
    {
        return lootGenerator.ListAvailableAffixes(definition, rarity, Level).Select(affix => affix.Range.Stat).Distinct().ToList();
    }
}
