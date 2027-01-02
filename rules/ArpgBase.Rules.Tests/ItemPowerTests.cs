using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Combat;
using ArpgBase.Items;
using ArpgBase.Players;
using ArpgBase.Players.Powers;
using ArpgBase.Skills;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class ItemPowerTests
{
    private const int KillSamples = 3000;

    private static readonly GameCatalog Catalog = new();
    private static readonly HitPower PlainHit = new(Element.Physical, 1f);
    private static readonly PowerMoment HealthyMoment = new(0.6f, false, 1f, 0.5f);

    [Fact]
    public void EveryUniqueHasItsOwnPower()
    {
        var uniques = Catalog.UniqueRules.Items;

        Assert.All(uniques, unique => Assert.True(unique.GrantedPowers.Count >= 1, unique.Id));
        Assert.All(
            uniques.SelectMany(unique => unique.GrantedPowers),
            power => Assert.Equal(-1, Catalog.GetItemPower(power.Kind).Describe(power.Value).IndexOf('{')));
        Assert.Equal(Enum.GetValues<ItemPowerKind>().Length, Catalog.ItemPowers.Count);
    }

    [Fact]
    public void EveryClassHasTwoHeroicsWithTwoEffectsAndTwoPowers()
    {
        var heroics = Catalog.UniqueRules.Items.Where(unique => unique.IsHeroic).ToList();

        Assert.All(Catalog.Classes, characterClass =>
            Assert.Equal(2, heroics.Count(heroic => heroic.ClassId == characterClass.Id)));
        Assert.All(heroics, heroic =>
        {
            Assert.Equal(2, heroic.Effects.Select(effect => effect.SkillId).Distinct().Count());
            Assert.Equal(2, heroic.GrantedPowers.Select(power => power.Kind).Distinct().Count());
            var ownSkillIds = Catalog.FindTrees(Catalog.GetClassOrDefault(heroic.ClassId))
                .Where(tree => tree.ClassId == heroic.ClassId)
                .SelectMany(tree => tree.Nodes)
                .Select(node => node.Id)
                .ToHashSet();
            Assert.All(heroic.Effects, effect => Assert.Contains(effect.SkillId, ownSkillIds));
        });
    }

    [Fact]
    public void HeroicChangesBothSkills()
    {
        var heroic = Catalog.GetItem("heroic_three_storms");
        var character = CreateWearer(heroic);

        Assert.All(heroic.Unique!.Effects, effect => Assert.Contains(
            character.Skills.CreateProfile(Catalog.GetSkill(effect.SkillId)).Transformations,
            transformation => transformation.Kind == effect.Transformation));
        Assert.Equal(2, character.ListEquippedPowers().Count());
    }

    [Theory]
    [InlineData("normal", false)]
    [InlineData("nightmare", true)]
    [InlineData("hell", true)]
    public void HeroicsStartInTheNightmare(string difficultyId, bool drops)
    {
        var roller = new LootRoller(Catalog, new LootGenerator(Catalog, new Random(4)), new Random(4));
        var place = new LootPlace(Catalog.Zones[0].Id, difficultyId, 40, null);
        var heroics = Enumerable.Range(0, KillSamples)
            .SelectMany(_ => roller.Roll(new BossLoot(place, "winter_queen"), 40).Items)
            .Where(loot => loot.Highlight == LootHighlight.Heroic)
            .ToList();

        Assert.Equal(drops, heroics.Count > 0);
        Assert.All(heroics, loot =>
        {
            Assert.True(loot.Item.IsUnidentified);
            Assert.Equal(Catalog.HeroicRarity.Id, loot.Item.RarityId);
        });
    }

    [Fact]
    public void FragmentsNeverBecomeHeroics()
    {
        Assert.All(Catalog.Bosses, boss => Assert.DoesNotContain(
            Catalog.FindBossUniques(boss.EnemyId), unique => unique.Unique!.IsHeroic));
    }

    [Fact]
    public void ExecutionerOnlyHelpsAgainstTheWounded()
    {
        var powers = Equip(new UniquePower(ItemPowerKind.Executioner, 0.4f));

        Assert.Equal(1f, powers.Sharpen(PlainHit, HealthyMoment).Multiplier);
        Assert.Equal(1.4f, powers.Sharpen(PlainHit, HealthyMoment with { TargetLifeRatio = 0.2f }).Multiplier, 3);
    }

    [Fact]
    public void EqualPowersKeepOnlyTheStrongest()
    {
        var powers = Equip(new UniquePower(ItemPowerKind.LastStand, 0.3f), new UniquePower(ItemPowerKind.LastStand, 0.5f));

        Assert.Equal(1.25f, powers.Sharpen(PlainHit, HealthyMoment with { OwnLifeRatio = 0.5f }).Multiplier, 3);
    }

    [Fact]
    public void FrenzyGrowsWithKillsAndFades()
    {
        var powers = Equip(new UniquePower(ItemPowerKind.Frenzy, 0.05f));
        for (var kill = 0; kill < 20; kill++)
        {
            powers.RecordKill();
        }

        Assert.Equal(1.3f, powers.Sharpen(PlainHit, HealthyMoment).Multiplier, 3);
        powers.Advance(6f);
        Assert.Equal(1f, powers.Sharpen(PlainHit, HealthyMoment).Multiplier);
    }

    [Fact]
    public void PrecisionBuildsUntilTheCritical()
    {
        var powers = Equip(new UniquePower(ItemPowerKind.Precision, 0.05f));
        powers.RecordHit(false);
        powers.RecordHit(false);

        Assert.Equal(0.1f, powers.Sharpen(PlainHit, HealthyMoment).CriticalChanceBonus, 3);
        powers.RecordHit(true);
        Assert.Equal(0f, powers.Sharpen(PlainHit, HealthyMoment).CriticalChanceBonus);
    }

    [Fact]
    public void CrescendoStrengthensTheFourthSkill()
    {
        var powers = Equip(new UniquePower(ItemPowerKind.Crescendo, 1f));
        var profile = CreateProfile("fireball");

        var multipliers = Enumerable.Range(0, 5).Select(_ => powers.Empower(profile).DamageMultiplier).ToList();

        Assert.Equal(
            new[] { 1f, 1f, 1f, 2f, 1f }.Select(factor => factor * profile.DamageMultiplier), multipliers);
    }

    [Fact]
    public void TimeHarvestCannotEmptyTheCooldownsAtOnce()
    {
        var powers = Equip(new UniquePower(ItemPowerKind.TimeHarvest, 0.3f));

        Assert.Equal(0.3f, powers.RecordKill());
        Assert.Equal(0f, powers.RecordKill());
        powers.Advance(1f);
        Assert.Equal(0.3f, powers.RecordKill());
    }

    [Fact]
    public void BloodPactFeedsSkillsButNotSummons()
    {
        var powers = Equip(new UniquePower(ItemPowerKind.BloodPact, 0.3f));
        var fireball = CreateProfile("fireball");
        var skeletons = CreateProfile("raise_skeletons");

        Assert.True(powers.IsFedByLife(fireball));
        Assert.Equal(fireball.DamageMultiplier * 1.3f, powers.Fortify(fireball).DamageMultiplier, 3);
        Assert.False(powers.IsFedByLife(skeletons));
        Assert.Same(skeletons, powers.Empower(skeletons));
    }

    [Fact]
    public void SacrificeNeverKills()
    {
        var vitals = new PlayerVitals(new Character(new() { ClassId = "arcanist" }, Catalog));

        for (var cast = 0; cast < 100; cast++)
        {
            vitals.TrySacrifice(0.02f);
        }

        Assert.True(vitals.IsAlive);
        Assert.False(vitals.TrySacrifice(0.5f));
    }

    private static ItemPowers Equip(params UniquePower[] equippedPowers)
    {
        var powers = new ItemPowers(Catalog);
        powers.Equip(equippedPowers);
        return powers;
    }

    private static SkillProfile CreateProfile(string skillId)
    {
        return new Character(new() { ClassId = "arcanist" }, Catalog).Skills.CreateProfile(Catalog.GetSkill(skillId));
    }

    private static Character CreateWearer(ItemDefinition definition)
    {
        var item = new LootGenerator(Catalog, new Random(1)).Create(definition, Catalog.HeroicRarity, 1);
        var save = new Persistence.CharacterSave { ClassId = definition.ClassId!, Equipment = new() { [definition.Slot] = item } };
        return new Character(save, Catalog);
    }
}
