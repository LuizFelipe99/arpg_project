using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using System.Text.Json;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class RulesOutsideGodotTests
{
    private static readonly GameCatalog Catalog = new();

    public static TheoryData<string> ClassIds => new(Catalog.Classes.Select(characterClass => characterClass.Id));

    [Theory]
    [MemberData(nameof(ClassIds))]
    public void EveryClassCreatesAPlayableCharacter(string classId)
    {
        var character = CreateCharacter(classId);

        Assert.Equal(1, character.Level);
        Assert.True(character.Stats.MaximumHealth > 0f);
        Assert.NotEqual(default, character.GetPalette(Element.Fire));
    }

    [Theory]
    [MemberData(nameof(ClassIds))]
    public void CharacterSurvivesASaveRoundTrip(string classId)
    {
        var savedContent = Serialize(CreateCharacter(classId).ToSave());
        var loadedSave = JsonSerializer.Deserialize<CharacterSave>(savedContent, SafeJsonFile.SerializerOptions)!;

        Assert.Equal(savedContent, Serialize(new Character(loadedSave, Catalog).ToSave()));
    }

    [Fact]
    public void TheBestiaryCountsKillsAndKeepsThemInTheSave()
    {
        var catalog = new GameCatalog();
        var entry = catalog.Bestiary.Entries[0];
        var character = new Character(new CharacterSave { EnemyKills = null! }, catalog);
        character.Bestiary.RecordKill(entry.EnemyId);
        character.Bestiary.RecordKill("training_dummy");

        var reopened = new Character(character.ToSave(), catalog);

        Assert.All(catalog.Bestiary.Entries, known => Assert.NotNull(catalog.GetEnemy(known.EnemyId)));
        Assert.Equal(1, reopened.Bestiary.CountKills(entry));
        Assert.Single(reopened.ToSave().EnemyKills);
        Assert.False(reopened.Bestiary.KnowsResistances(entry));
    }

    [Fact]
    public void ChaosEssenceKeepsBaseItemAndRerollsBonuses()
    {
        var lootGenerator = new LootGenerator(Catalog, new Random(3));
        var item = lootGenerator.Create(Catalog.Items[0], Catalog.GetRarity("rare"), 20);

        var modifiedItem = new EssenceCrafter(Catalog, lootGenerator, Catalog.Classes[0]).Apply(item, Catalog.GetEssence("chaos"));

        Assert.NotNull(modifiedItem);
        Assert.Equal(item.DefinitionId, modifiedItem.DefinitionId);
        Assert.Equal(item.ItemLevel, modifiedItem.ItemLevel);
        Assert.NotEqual(item.Stats, modifiedItem.Stats);
    }

    private static Character CreateCharacter(string classId)
    {
        var factory = new CharacterFactory(Catalog, new Random(1));
        return new Character(factory.Create("Teste", Catalog.GetClassOrDefault(classId)), Catalog);
    }

    private static string Serialize(CharacterSave save) => JsonSerializer.Serialize(save, SafeJsonFile.SerializerOptions);

    [Fact]
    public void EveryZoneHasExactlyOneWeather()
    {
        Assert.All(Catalog.Zones, zone => Assert.Single(Catalog.Weathers, weather => weather.ZoneIds.Contains(zone.Id)));
        Assert.All(Catalog.Weathers, weather => Assert.NotEmpty(weather.Colors));
    }
}
