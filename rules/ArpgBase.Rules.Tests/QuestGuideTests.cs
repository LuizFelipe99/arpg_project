using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.Players;
using ArpgBase.Quests;
using ArpgBase.World;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class QuestGuideTests
{
    private static readonly GameCatalog Catalog = new();

    [Fact]
    public void EveryQuestAlwaysSaysWhatToDo()
    {
        foreach (var hero in CreateHeroes())
        {
            foreach (var quest in hero.Quests.Chapters.SelectMany(chapter => chapter.Quests))
            {
                Assert.NotEmpty(hero.Quests.Guide.ListSteps(quest));
                foreach (var zone in Catalog.Zones)
                {
                    Assert.NotEqual(string.Empty, hero.Quests.Guide.Advise(quest, zone).Text);
                }

                Assert.NotEqual(string.Empty, hero.Quests.Guide.Advise(quest, null).Text);
            }
        }
    }

    [Fact]
    public void ANewHeroIsSentToTheFirstMap()
    {
        var hero = CreateHero();
        var quest = hero.Quests.CurrentQuest!;

        var advice = hero.Quests.Guide.Advise(quest, Catalog.GetZone("act1_town"));

        Assert.Equal("act1_orcs", quest.Id);
        Assert.Equal("act1_map1", advice.ZoneId);
        Assert.Equal(QuestLandmark.Waypoint, advice.Landmark);
    }

    [Fact]
    public void APathGoesThroughExitThenWaypoint()
    {
        var hero = CreateHero();
        var quest = Catalog.Quests.FindQuest("act1_embers")!;

        Assert.Equal(QuestLandmark.Exit, Advise(hero, quest, "act1_map1").Landmark);
        Assert.Equal(QuestLandmark.Waypoint, Advise(hero, quest, "act1_map2").Landmark);
        hero.World.TryUnlock(Catalog.GetZone("act1_map2"));
        Assert.Equal(QuestLandmark.Exit, Advise(hero, quest, "act1_map2").Landmark);
        Assert.Equal("act1_map2", Advise(hero, quest, "act1_town").ZoneId);
        hero.World.TryUnlock(Catalog.GetZone("act1_map3"));
        Assert.True(hero.Quests.CanClaim(quest));
        Assert.Equal(QuestLandmark.Giver, Advise(hero, quest, "act1_town").Landmark);
    }

    [Fact]
    public void TheBossIsNamedAndReachedOnFoot()
    {
        var hero = CreateHero("act1_map2", "act1_map3", "act1_map4");
        var quest = Catalog.Quests.FindQuest("act1_boss")!;

        Assert.Equal(QuestLandmark.Exit, Advise(hero, quest, "act1_map4").Landmark);
        Assert.Contains("Ignaroth", Advise(hero, quest, "act1_boss").Text, StringComparison.Ordinal);
    }

    [Fact]
    public void AFollowedQuestStaysInTheSaveUntilItIsPaid()
    {
        var hero = CreateHero();
        var quest = Catalog.Quests.FindQuest("act1_elites")!;
        hero.Quests.Follow(quest);

        var loadedHero = new Character(hero.ToSave(), Catalog);
        Assert.Equal(quest, loadedHero.Quests.CurrentQuest);
        loadedHero.Quests.MarkClaimed([quest.Id]);
        Assert.NotEqual(quest, loadedHero.Quests.CurrentQuest);
    }

    [Fact]
    public void AQuestOfALockedActCannotBeFollowed()
    {
        var hero = CreateHero();

        hero.Quests.Follow(Catalog.Quests.FindQuest("act3_wolves")!);

        Assert.Equal("act1_orcs", hero.Quests.CurrentQuest!.Id);
    }

    private static QuestAdvice Advise(Character hero, QuestDefinition quest, string zoneId) =>
        hero.Quests.Guide.Advise(quest, Catalog.GetZone(zoneId));

    private static Character CreateHero(params string[] unlockedZoneIds)
    {
        var save = new CharacterFactory(Catalog, new Random(1)).Create("Guiado", Catalog.Classes[0]);
        return new Character(save with { UnlockedZoneIds = [.. unlockedZoneIds] }, Catalog);
    }

    private static IEnumerable<Character> CreateHeroes()
    {
        yield return CreateHero();
        yield return CreateHero("act1_map2", "act1_map3", "act1_map4", "act2_town");
        foreach (var difficulty in Catalog.Difficulties)
        {
            var clearedIds = Catalog.Difficulties
                .TakeWhile(candidate => candidate != difficulty)
                .Append(difficulty)
                .Select(candidate => candidate.Id);
            var save = new CharacterFactory(Catalog, new Random(1)).Create("Guiado", Catalog.Classes[0]);
            yield return new Character(
                save with { ClearedDifficultyIds = [.. clearedIds], DifficultyId = difficulty.Id, HighestRiftLevel = 5 },
                Catalog);
        }
    }
}
