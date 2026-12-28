using ArpgBase.Actions;
using ArpgBase.Authority;
using ArpgBase.Core;
using ArpgBase.Inspection;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class UnidentifiedItemTests
{
    private const int ItemLevel = 40;
    private const int VictoryCount = 200;
    private const string UniqueId = "unique_ignaroth_axe";

    private static readonly GameCatalog Catalog = new();

    [Fact]
    public void BossUniquesDropUnidentifiedAndOtherItemsDoNot()
    {
        var random = new Random(3);
        var roller = new LootRoller(Catalog, new LootGenerator(Catalog, random), random);
        var victory = new BossLoot(new LootPlace("act1_map4", "normal", 8), "ember_devourer");

        var items = Enumerable.Range(0, VictoryCount)
            .SelectMany(_ => roller.Roll(victory, 8).Items)
            .Select(lootItem => lootItem.Item)
            .ToList();

        Assert.Contains(items, item => item.IsUnidentified);
        Assert.All(items, item => Assert.Equal(Catalog.GetItem(item.DefinitionId).IsUnique, item.IsUnidentified));
    }

    [Fact]
    public async Task IdentifyingRollsTheItemOnlyOnce()
    {
        var hiddenItem = CreateHiddenItem();
        var save = CreateOwner(hiddenItem).ToSave();
        var state = new AccountState(Guid.NewGuid(), new Dictionary<Guid, CharacterSave> { [save.Id] = save });

        var firstResult = await IdentifyAsync(state, save.Id, hiddenItem.Id);
        var secondResult = await IdentifyAsync(firstResult.State, save.Id, hiddenItem.Id);

        var item = Assert.Single(firstResult.State.Characters[save.Id].Inventory);
        Assert.True(firstResult.Outcome.IsCompleted);
        Assert.False(secondResult.Outcome.IsCompleted);
        Assert.Equal(ItemFingerprint.Create(firstResult.Outcome.Item!), ItemFingerprint.Create(item));
        Assert.Equal(hiddenItem.Id, item.Id);
        Assert.Equal(UniqueId, item.DefinitionId);
        Assert.Equal(ItemLevel, item.ItemLevel);
        Assert.Equal(Catalog.UniqueRarity.AffixCount + 1, item.Stats.Count);
    }

    [Fact]
    public void AnUnidentifiedItemCannotBeEquippedOrCrafted()
    {
        var hiddenItem = CreateHiddenItem();
        var character = CreateOwner(hiddenItem);
        var crafter = new EssenceCrafter(Catalog, new LootGenerator(Catalog, new Random(1)), character.Class);

        Assert.False(character.TryEquip(hiddenItem));
        Assert.All(Catalog.Essences, essence => Assert.NotNull(crafter.FindRejection(hiddenItem, essence)));
        Assert.NotNull(new GemSocketer(Catalog).FindSocketRejection(hiddenItem));
    }

    private static Task<ActionResult> IdentifyAsync(AccountState state, Guid characterId, Guid itemId)
    {
        var authority = new AccountAuthority(Catalog, SaveLimits.Load());
        return authority.RunAsync(state, characterId, new IdentifyItem(itemId), null!, null!, DateTimeOffset.UnixEpoch);
    }

    private static ItemInstance CreateHiddenItem()
    {
        return LootGenerator.CreateUnidentified(Catalog.GetItem(UniqueId), Catalog.UniqueRarity, ItemLevel);
    }

    private static Character CreateOwner(ItemInstance item)
    {
        var characterClass = Catalog.Classes.First(candidate =>
            Catalog.IsSameFamily(Catalog.GetItem(UniqueId).ClassId, candidate));
        var save = new CharacterFactory(Catalog, new Random(1)).Create("Dono", characterClass);
        return new Character(save with { Inventory = [item] }, Catalog);
    }
}
