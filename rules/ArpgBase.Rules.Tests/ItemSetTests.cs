using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using ArpgBase.Skills;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class ItemSetTests
{
    private const int ItemLevel = 60;
    private const int FocusStatsPerPiece = 2;

    private static readonly GameCatalog Catalog = new();

    public static TheoryData<string> SetIds => [.. Catalog.BuildRules.Builds.Select(build => build.Id)];

    [Theory]
    [MemberData(nameof(SetIds))]
    public void ASetCanBeCompletedWithoutAShield(string setId)
    {
        var slots = FindPieces(setId).Select(piece => piece.Slot).Where(slot => slot != EquipmentSlot.Shield).Distinct();

        Assert.True(slots.Count() > FindSet(setId).Tiers.Max(tier => tier.Pieces));
    }

    [Theory]
    [MemberData(nameof(SetIds))]
    public void SetEffectsBelongToSkillsOfTheClass(string setId)
    {
        var set = FindSet(setId);
        var skillIds = Catalog.FindTrees(Catalog.GetClassOrDefault(set.ClassId)).SelectMany(tree => tree.Nodes).Select(node => node.Id).ToList();

        Assert.All(set.Tiers.SelectMany(tier => tier.SkillEffects), effect =>
        {
            Assert.Contains(effect.SkillId, skillIds);
            Assert.True(effect.Transformation is null || Catalog.Augments.Any(augment =>
                augment.SkillId == effect.SkillId && augment.Transformation == effect.Transformation));
        });
    }

    [Theory]
    [MemberData(nameof(SetIds))]
    public void EveryPieceRollsBonusesOfTheSet(string setId)
    {
        var lootGenerator = new LootGenerator(Catalog, new Random(1));
        var focusStats = FindSet(setId).FocusStats;

        Assert.All(FindPieces(setId), piece => Assert.True(
            lootGenerator.ListAvailableAffixes(piece, Catalog.GetRarity("legendary"), ItemLevel)
                .Select(affix => affix.Range.Stat)
                .Distinct()
                .Count(focusStats.Contains) >= FocusStatsPerPiece,
            piece.Id));
    }

    [Fact]
    public void TheRaiderSetChangesTheWhirlwindPieceByPiece()
    {
        var plainProfile = FindWhirlwind(CreateRaider(0));
        var fourPieceProfile = FindWhirlwind(CreateRaider(4));
        var sixPieceProfile = FindWhirlwind(CreateRaider(6));

        Assert.Equal(0f, plainProfile.FinalBlast);
        Assert.True(fourPieceProfile.Radius > plainProfile.Radius);
        Assert.Equal(0f, fourPieceProfile.FinalBlast);
        Assert.Equal(3f, sixPieceProfile.FinalBlast);
        Assert.True(sixPieceProfile.Has(SkillTransformation.Pulling));
    }

    [Fact]
    public void TwoPiecesGiveTheStatBonus()
    {
        Assert.Equal(0f, CreateRaider(1).EquippedSets.ListStats().Sum(roll => roll.Value));
        Assert.Equal(0.08f, CreateRaider(2).EquippedSets.ListStats().Sum(roll => roll.Value), 3);
    }

    [Fact]
    public void TheBondTurnsAnItemIntoASetPieceAndKeepsItsBonuses()
    {
        var lootGenerator = new LootGenerator(Catalog, new Random(4));
        var crafter = new EssenceCrafter(Catalog, lootGenerator, Catalog.GetClassOrDefault("viking"));
        var bond = Catalog.GetEssence("bond");
        var boots = lootGenerator.Create(Catalog.GetItem("studded_boots"), Catalog.GetRarity("rare"), ItemLevel);

        var boundBoots = crafter.Apply(boots, bond)!;
        var reboundBoots = crafter.Apply(boundBoots, bond)!;

        Assert.Equal("warrior", Catalog.GetClassOrDefault(Catalog.GetItem(boundBoots.DefinitionId).Build!.ClassId).FamilyId);
        Assert.Equal(boots.Stats, boundBoots.Stats);
        Assert.NotEqual(boundBoots.DefinitionId, reboundBoots.DefinitionId);
    }

    [Fact]
    public void TheBondRefusesCommonUniqueAndForeignItems()
    {
        var lootGenerator = new LootGenerator(Catalog, new Random(4));
        var crafter = new EssenceCrafter(Catalog, lootGenerator, Catalog.GetClassOrDefault("viking"));
        var bond = Catalog.GetEssence("bond");
        var commonBoots = lootGenerator.Create(Catalog.GetItem("studded_boots"), Catalog.GetRarity("common"), ItemLevel);
        var uniqueAxe = lootGenerator.Create(Catalog.GetItem("unique_ignaroth_axe"), Catalog.UniqueRarity, ItemLevel);
        var mageRobe = lootGenerator.Create(Catalog.GetItem("runic_robe"), Catalog.GetRarity("rare"), ItemLevel);

        Assert.All([commonBoots, uniqueAxe, mageRobe], item => Assert.NotNull(crafter.FindRejection(item, bond)));
    }

    private static BuildDefinition FindSet(string setId) => Catalog.BuildRules.Builds.Single(build => build.Id == setId);

    private static List<ItemDefinition> FindPieces(string setId)
    {
        return Catalog.BuildItems.Where(item => item.Build!.Id == setId).ToList();
    }

    private static SkillProfile FindWhirlwind(Character character)
    {
        return character.Skills.CreateProfile(Catalog.GetSkill("whirlwind"));
    }

    private static Character CreateRaider(int pieceCount)
    {
        var lootGenerator = new LootGenerator(Catalog, new Random(2));
        var equipment = FindPieces("raider")
            .DistinctBy(piece => piece.Slot)
            .Take(pieceCount)
            .ToDictionary(piece => piece.Slot, piece => lootGenerator.Create(piece, Catalog.GetRarity("rare"), ItemLevel));
        return new Character(new CharacterSave { ClassId = "viking", Level = ItemLevel, Equipment = equipment }, Catalog);
    }
}
