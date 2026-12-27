using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class CharacterChangeTests
{
    private readonly GameCatalog _catalog = new();

    [Fact]
    public void ExperienceKeepsTheSameStatsUntilALevelUp()
    {
        var character = CreateCharacter(20);
        var stats = character.Stats;
        var changeCount = 0;
        character.Changed += () => changeCount++;
        character.GainExperience(1f);
        Assert.Same(stats, character.Stats);
        Assert.Equal(1, changeCount);
        character.GainExperience(character.ExperienceToNextLevel);
        Assert.NotSame(stats, character.Stats);
        Assert.Equal(21, character.Level);
    }

    [Fact]
    public void ASkillProfileIsReusedUntilTheSkillChanges()
    {
        var character = CreateCharacter(40);
        var node = character.Skills.Trees.SelectMany(tree => tree.Nodes)
            .First(candidate => character.Skills.IsUnlocked(candidate) && _catalog.FindSkill(candidate.Id) is not null);
        var skill = _catalog.GetSkill(node.Id);
        character.Skills.Invest(node, 1);
        var firstProfile = character.Skills.CreateProfile(skill);
        Assert.Same(firstProfile, character.Skills.CreateProfile(skill));
        character.Skills.Invest(node, 3);
        Assert.True(character.Skills.CreateProfile(skill).DamageMultiplier > firstProfile.DamageMultiplier);
    }

    [Fact]
    public void TakingOffAnItemRecalculatesTheStats()
    {
        var character = CreateCharacter(1);
        var damage = character.Stats.Damage;
        character.Unequip(EquipmentSlot.Weapon);
        Assert.True(character.Stats.Damage < damage);
    }

    private Character CreateCharacter(int level)
    {
        var characterClass = _catalog.Classes.First(candidate => candidate.Id == "viking");
        var save = new CharacterFactory(_catalog, new Random(1)).Create("Teste", characterClass) with { Level = level };
        return new Character(save, _catalog);
    }
}
