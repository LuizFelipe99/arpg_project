using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class ResistanceTests
{
    private const int Level = 60;
    private const float Hit = 100f;
    private const float Tolerance = 0.01f;

    private static readonly GameCatalog Catalog = new();

    [Fact]
    public void ANewHeroHasNoResistance()
    {
        var stats = CreateHero().Stats;

        Assert.All(ElementStats.ResistibleElements, element => Assert.Equal(0f, stats.GetResistance(element), Tolerance));
    }

    [Fact]
    public void AResistanceOnlyReducesItsOwnElement()
    {
        var stats = CreateHero(new StatRoll(StatType.FireResistance, 0.4f)).Stats;

        Assert.Equal(stats.CalculateDamageTaken(Hit, Element.Physical) * 0.6f, stats.CalculateDamageTaken(Hit, Element.Fire), Tolerance);
        Assert.Equal(stats.CalculateDamageTaken(Hit, Element.Physical), stats.CalculateDamageTaken(Hit, Element.Ice), Tolerance);
    }

    [Fact]
    public void AllResistancesAddToEveryElementButPhysical()
    {
        var stats = CreateHero(new StatRoll(StatType.AllResistances, 0.2f), new StatRoll(StatType.IceResistance, 0.1f)).Stats;

        Assert.Equal(0.3f, stats.GetResistance(Element.Ice), Tolerance);
        Assert.Equal(0.2f, stats.GetResistance(Element.Death), Tolerance);
        Assert.Equal(0f, stats.GetResistance(Element.Physical), Tolerance);
    }

    [Fact]
    public void ResistanceStopsAtSeventyFivePercent()
    {
        var stats = CreateHero(new StatRoll(StatType.PoisonResistance, 2f)).Stats;

        Assert.Equal(0.75f, stats.GetResistance(Element.Poison), Tolerance);
        Assert.Equal(2f, stats.GetUncappedResistance(Element.Poison), Tolerance);
        Assert.Equal(
            stats.CalculateDamageTaken(Hit, Element.Physical) * 0.25f, stats.CalculateDamageTaken(Hit, Element.Poison), Tolerance);
    }

    [Fact]
    public void AGemGivesResistanceToTheHero()
    {
        var item = new LootGenerator(Catalog, new Random(1)).Create(
            Catalog.GetItem("iron_helmet"), Catalog.GetRarity("common"), Level) with { SocketCount = 1 };
        var socketed = new GemSocketer(Catalog).Socket(item, Catalog.GetGem("gem_fire_opal_4"))!;
        var hero = new Character(
            new() { ClassId = "viking", Level = Level, Equipment = new() { [EquipmentSlot.Helmet] = socketed } }, Catalog);

        Assert.Equal(0.05f, hero.Stats.GetResistance(Element.Fire), Tolerance);
    }

    [Theory]
    [InlineData(StatType.FireResistance)]
    [InlineData(StatType.IceResistance)]
    [InlineData(StatType.LightningResistance)]
    [InlineData(StatType.DeathResistance)]
    [InlineData(StatType.PoisonResistance)]
    [InlineData(StatType.AllResistances)]
    public void EveryResistanceExistsOnItemsAndGems(StatType stat)
    {
        Assert.Contains(Catalog.Affixes, affix => affix.Range.Stat == stat);
        Assert.Contains(Catalog.GemRules.Types, type => type.Stat == stat);
        Assert.DoesNotContain(Catalog.Affixes, affix => affix.Range.Stat == stat && affix.Slots.Contains(EquipmentSlot.Weapon));
    }

    [Fact]
    public void EveryGemHasAPlaceInTheStash()
    {
        var storedIds = Catalog.StashCurrencySlots.Select(currency => currency.CurrencyId).ToHashSet();

        Assert.All(Catalog.Gems, gem => Assert.True(storedIds.Contains(gem.Id), gem.Id));
    }

    private static Character CreateHero(params StatRoll[] bonuses)
    {
        var helmet = new ItemInstance(
            Guid.NewGuid(), "iron_helmet", "rare", Level, [new StatRoll(StatType.Armor, 50f), .. bonuses]);
        return new Character(
            new() { ClassId = "viking", Level = Level, Equipment = new() { [EquipmentSlot.Helmet] = helmet } }, Catalog);
    }
}
