using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using ArpgBase.Skills;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class MinionTests
{
    private const int Level = 60;
    private const int SkeletonsFromSkill = 4;
    private const float Tolerance = 0.001f;

    private static readonly GameCatalog Catalog = new();

    [Fact]
    public void TheSkillAloneRaisesOnlySkeletons()
    {
        var squad = Assert.Single(CreateNecromancer([]).Skills.FindSquads());

        Assert.Equal("skeleton", squad.Definition.Id);
        Assert.Equal(SkeletonsFromSkill, squad.Count);
    }

    [Fact]
    public void WithoutTheSkillNothingIsCounted()
    {
        var save = CreateSave([]) with { SkillRanks = [] };

        Assert.Empty(new Character(save, Catalog).Skills.FindSquads());
    }

    [Fact]
    public void AnItemRaisesOneMoreSkeleton()
    {
        var necromancer = CreateNecromancer([], new StatRoll(StatType.MinionSkeletons, 1f));

        Assert.Equal(SkeletonsFromSkill + 1, CountMinions(necromancer, "skeleton"));
    }

    [Fact]
    public void EachPointInTheTreeRaisesOneMoreArcherOrMage()
    {
        var necromancer = CreateNecromancer(new() { ["bone_archers"] = 3, ["bone_mages"] = 2 });

        Assert.Equal(3, CountMinions(necromancer, "archer"));
        Assert.Equal(2, CountMinions(necromancer, "mage"));
    }

    [Fact]
    public void ItemBonusesReachEverySquad()
    {
        var ranks = new Dictionary<string, int> { ["bone_archers"] = 1, ["bone_mages"] = 1 };
        var plainSquads = CreateNecromancer(ranks).Skills.FindSquads().ToList();
        var geared = CreateNecromancer(
            ranks, new StatRoll(StatType.MinionAttackSpeed, 0.1f), new StatRoll(StatType.MinionHealth, 0.2f));

        Assert.All(geared.Skills.FindSquads().Zip(plainSquads), pair =>
        {
            Assert.Equal(pair.Second.Pace * 1.1f, pair.First.Pace, Tolerance);
            Assert.Equal(pair.Second.HealthRatio * 1.2f, pair.First.HealthRatio, Tolerance);
        });
    }

    [Theory]
    [InlineData(StatType.MinionSkeletons, 1f)]
    [InlineData(StatType.MinionArchers, 1f)]
    [InlineData(StatType.MinionMages, 1f)]
    [InlineData(StatType.MinionDamage, 0.1f)]
    [InlineData(StatType.MinionAttackSpeed, 0.1f)]
    public void OffensiveBonusesRaiseTheShownDamage(StatType stat, float value)
    {
        Assert.True(EstimateDamage(CreateNecromancer([], new StatRoll(stat, value))) > EstimateDamage(CreateNecromancer([])));
    }

    [Fact]
    public void OnlyTheNecromancerBenefitsFromMinionBonuses()
    {
        var commanders = Catalog.Classes.Where(characterClass => characterClass.BenefitsFrom(StatType.MinionDamage));

        Assert.Equal("necromancer", Assert.Single(commanders).Id);
    }

    [Fact]
    public void EveryMinionBonusCanBeFoundOnItems()
    {
        var minionStats = Enum.GetValues<StatType>().Where(MinionStats.Includes);

        Assert.All(minionStats, stat => Assert.Contains(Catalog.Affixes, affix => affix.Range.Stat == stat));
    }

    [Fact]
    public void ThePactMakesMinionsEternalAndTougher()
    {
        var mortal = CreateNecromancer([]);
        var pact = CreateNecromancer(new() { ["eternal_pact"] = 1 });

        Assert.False(CreateProfile(mortal).HasEternalMinions);
        Assert.True(CreateProfile(pact).HasEternalMinions);
        Assert.True(CreateProfile(pact).Squads[0].HealthRatio > CreateProfile(mortal).Squads[0].HealthRatio);
    }

    [Fact]
    public void ThePactDoesNotChangeTheShownDamage()
    {
        Assert.Equal(
            EstimateDamage(CreateNecromancer([])),
            EstimateDamage(CreateNecromancer(new() { ["eternal_pact"] = 5 })),
            Tolerance);
    }

    [Fact]
    public void PoisonAndMinionDamageMultiplyEachOther()
    {
        var poison = new StatRoll(StatType.PoisonDamage, 0.2f);
        var minion = new StatRoll(StatType.MinionDamage, 0.2f);
        var plainDamage = EstimateDamage(CreateNecromancer([]));

        Assert.Equal(1.2f, EstimateDamage(CreateNecromancer([], poison)) / plainDamage, Tolerance);
        Assert.Equal(1.2f, EstimateDamage(CreateNecromancer([], minion)) / plainDamage, Tolerance);
        Assert.Equal(1.44f, EstimateDamage(CreateNecromancer([], poison, minion)) / plainDamage, Tolerance);
    }

    private static int CountMinions(Character character, string definitionId)
    {
        return character.Skills.FindSquads().Where(squad => squad.Definition.Id == definitionId).Sum(squad => squad.Count);
    }

    private static float EstimateDamage(Character character)
    {
        return new DamageEstimator(Catalog, character).EstimateSkill(CreateProfile(character)).DamagePerSecond;
    }

    private static SkillProfile CreateProfile(Character character)
    {
        return character.Skills.CreateProfile(Catalog.GetSkill("raise_skeletons"));
    }

    private static Character CreateNecromancer(Dictionary<string, int> passiveRanks, params StatRoll[] bonuses)
    {
        return new Character(CreateSave(passiveRanks, bonuses), Catalog);
    }

    private static CharacterSave CreateSave(Dictionary<string, int> passiveRanks, params StatRoll[] bonuses)
    {
        var wand = new ItemInstance(
            Guid.NewGuid(), "poison_wand", "rare", Level, [new StatRoll(StatType.Damage, 10f), .. bonuses]);
        return new CharacterSave
        {
            ClassId = "necromancer",
            Level = Level,
            SkillRanks = new Dictionary<string, int>(passiveRanks) { ["raise_skeletons"] = 1 },
            Equipment = new() { [EquipmentSlot.Weapon] = wand }
        };
    }
}
