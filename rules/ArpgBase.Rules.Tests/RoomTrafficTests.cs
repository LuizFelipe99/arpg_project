using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Online;
using ArpgBase.Players;
using Godot;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class RoomTrafficTests
{
    private readonly GameCatalog _catalog = new();

    [Fact]
    public void FightingDoesNotChangeTheLoadoutSentToFriends()
    {
        var character = CreateCharacter();
        var serializer = new LoadoutSerializer(_catalog);
        var loadout = serializer.Serialize(character);
        character.Paragon.GainExperience(500f);
        character.PotionBelt.AddCharges(5);
        character.Essences.TryAdd(_catalog.Essences[0].Id, 3);
        character.Bestiary.RecordKill(_catalog.Bestiary.Entries[0].EnemyId);
        character.Quests.RecordKill(_catalog.GetZone("act1_map1"), true);
        Assert.Equal(loadout, serializer.Serialize(character));
    }

    [Fact]
    public void InvestingInASkillChangesTheLoadoutSentToFriends()
    {
        var character = CreateCharacter();
        var serializer = new LoadoutSerializer(_catalog);
        var loadout = serializer.Serialize(character);
        var node = character.Skills.Trees.SelectMany(tree => tree.Nodes).First(character.Skills.IsUnlocked);
        character.Skills.Invest(node, 1);
        var changedLoadout = serializer.Serialize(character);
        Assert.NotEqual(loadout, changedLoadout);
        Assert.Equal(character.Skills.Book.Ranks, serializer.Deserialize(changedLoadout)!.SkillRanks);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void AHitArrivesWithTheSameTraits(bool isCritical, bool isPeriodic)
    {
        foreach (var element in Enum.GetValues<Element>())
        {
            var hit = new AllyHit(7, 12.5f, Vector2.Right, element, isCritical, isPeriodic);
            var receivedHit = AllyHit.Read(hit.NetworkId, hit.Amount, hit.Direction, hit.Traits);
            Assert.Equal(hit, receivedHit);
            Assert.True(receivedHit.IsValid);
        }
    }

    private Character CreateCharacter()
    {
        var characterClass = _catalog.Classes.First(candidate => candidate.Id == "viking");
        var save = new CharacterFactory(_catalog, new Random(1)).Create("Teste", characterClass) with { Level = 100 };
        return new Character(save, _catalog);
    }
}
