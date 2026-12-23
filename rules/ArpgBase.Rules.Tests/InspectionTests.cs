using ArpgBase.Core;
using ArpgBase.Inspection;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class InspectionTests
{
    private static readonly GameCatalog Catalog = new();
    private static readonly int[] ItemLevels = [1, 7, 20, 45, 73, 100];

    private readonly ItemInspector _items = new(Catalog);
    private readonly CharacterInspector _characters = new(Catalog);
    private readonly AccountInspector _accounts = new(Catalog, SaveLimits.Load());

    [Fact]
    public void EveryItemTheGameCanCreateIsAccepted()
    {
        var random = new Random(11);
        var lootGenerator = new LootGenerator(Catalog, random);
        var crafter = new EssenceCrafter(Catalog, lootGenerator);
        var upgrader = new LegacyItemUpgrader(Catalog);
        foreach (var definition in Catalog.Items)
        {
            foreach (var rarity in Catalog.Rarities)
            {
                foreach (var itemLevel in ItemLevels)
                {
                    var item = lootGenerator.Create(definition, rarity, itemLevel);
                    AssertAccepted(item);
                    AssertAccepted(upgrader.Upgrade(CraftAtRandom(item, crafter, random)));
                }
            }
        }
    }

    [Fact]
    public void EveryNewCharacterIsAccepted()
    {
        foreach (var characterClass in Catalog.Classes)
        {
            var save = new CharacterFactory(Catalog, new Random(5)).Create("Teste", characterClass);

            Assert.Null(_characters.FindProblem(save));
            Assert.Null(_characters.FindProblem(new Character(save, Catalog).ToSave()));
        }
    }

    [Fact]
    public void EditedItemsAreRefused()
    {
        var rarity = Catalog.GetRarity("rare");
        var item = new LootGenerator(Catalog, new Random(2)).Create(Catalog.Items[0], rarity, 20);
        var strongRoll = item.Stats[0] with { Value = item.Stats[0].Value * 5f };

        AssertRefused(item with { Stats = [strongRoll, .. item.Stats.Skip(1)] });
        AssertRefused(item with { Stats = [.. item.Stats, .. item.Stats] });
        AssertRefused(item with { ItemLevel = 5000 });
        AssertRefused(item with { SocketCount = rarity.MaximumSockets + 1 });
        AssertRefused(item with { DefinitionId = "espada_inventada" });
        AssertRefused(item with { Stats = [new StatRoll(item.Stats[0].Stat, float.PositiveInfinity)] });
    }

    [Fact]
    public void PointsAboveTheLevelAreRefused()
    {
        var save = new CharacterFactory(Catalog, new Random(5)).Create("Teste", Catalog.Classes[0]);

        Assert.NotNull(_characters.FindProblem(save with { Level = 101 }));
        Assert.NotNull(_characters.FindProblem(save with { ParagonLevel = 3 }));
        Assert.NotNull(_characters.FindProblem(save with
        {
            AttributePoints = new Dictionary<CharacterAttribute, int> { [CharacterAttribute.Strength] = 500 }
        }));
        Assert.NotNull(_characters.FindProblem(save with
        {
            AttributePoints = new Dictionary<CharacterAttribute, int>
            {
                [CharacterAttribute.Strength] = 500,
                [CharacterAttribute.Vitality] = -500
            }
        }));
    }

    [Fact]
    public void TheSameItemInTwoPlacesIsRefused()
    {
        var first = CreateCharacter("Primeiro");
        var second = CreateCharacter("Segundo") with { Equipment = first.Equipment };
        var empty = Contain(null);

        Assert.Null(_accounts.FindProblem(empty, Contain(null, first)));
        Assert.NotNull(_accounts.FindProblem(empty, Contain(null, first, second)));
        Assert.NotNull(_accounts.FindProblem(empty, Contain(Store(first.Equipment.Values.First()), first)));
    }

    [Fact]
    public void ANewCharacterCannotArriveAtTheMaximumLevel()
    {
        var strong = CreateCharacter("Pronto") with { Level = 100 };

        Assert.NotNull(_accounts.FindProblem(Contain(null), Contain(null, strong)));
        Assert.Null(_accounts.FindProblem(Contain(null, strong with { Level = 99 }), Contain(null, strong)));
    }

    [Fact]
    public void AnAcceptedItemSurvivesABalanceChange()
    {
        var item = new LootGenerator(Catalog, new Random(2)).Create(Catalog.Items[0], Catalog.GetRarity("rare"), 20);
        var oldItem = item with { Stats = [item.Stats[0] with { Value = 99999f }, .. item.Stats.Skip(1)] };
        var movedItem = oldItem with { Stats = [.. oldItem.Stats] };

        Assert.Null(_accounts.FindProblem(Contain(Store(oldItem)), Contain(Store(movedItem))));
        Assert.NotNull(_accounts.FindProblem(Contain(Store(item)), Contain(Store(oldItem))));
    }

    [Fact]
    public void IncompleteDocumentsDoNotBreakTheInspection()
    {
        var save = CreateCharacter("Vazio") with { Inventory = null!, Equipment = null!, SkillRanks = null! };
        var emptyItem = new ItemInstance(Guid.NewGuid(), null!, null!, 1, null!);

        Assert.Null(_accounts.FindProblem(Contain(null), Contain(null, save)));
        Assert.NotNull(_accounts.FindProblem(Contain(null), Contain(null, save with { Inventory = [null!] })));
        Assert.NotNull(_accounts.FindProblem(Contain(null), Contain(null, save with { Inventory = [emptyItem] })));
        Assert.NotNull(_accounts.FindProblem(Contain(null), Contain(new StashSave { Tabs = [null!] })));
    }

    private static CharacterSave CreateCharacter(string name)
    {
        return new CharacterFactory(Catalog, new Random(5)).Create(name, Catalog.Classes[0]);
    }

    private static StashSave Store(ItemInstance item)
    {
        return new StashSave { Tabs = [new StashTabSave { Items = { [0] = item } }] };
    }

    private static AccountContents Contain(StashSave? stash, params CharacterSave[] characters)
    {
        var characterIds = characters.Select((save, position) => (save, new Guid(position + 1, 0, 0, new byte[8])));
        return new AccountContents(characterIds.ToDictionary(entry => entry.Item2, entry => entry.save), stash);
    }

    private static ItemInstance CraftAtRandom(ItemInstance item, EssenceCrafter crafter, Random random)
    {
        var socketer = new GemSocketer(Catalog);
        for (var step = 0; step < 6; step++)
        {
            var essence = Catalog.Essences[random.Next(Catalog.Essences.Count)];
            var choices = crafter.ListChoosableAffixes(item, essence);
            var chosenStat = choices.Count == 0 ? (StatType?)null : choices[random.Next(choices.Count)].Stat;
            item = crafter.Apply(item, essence, chosenStat) ?? item;
            item = socketer.Socket(item, Catalog.Gems[random.Next(Catalog.Gems.Count)]) ?? item;
        }

        return item;
    }

    private void AssertAccepted(ItemInstance item) => Assert.Null(_items.FindProblem(item));

    private void AssertRefused(ItemInstance item) => Assert.NotNull(_items.FindProblem(item));
}
