using ArpgBase.Core;
using ArpgBase.Items;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class SlotAffinityTests
{
    private const int ItemLevel = 60;
    private const int SamplesPerSlot = 60;
    private const int MinimumStatVariety = 7;

    private static readonly GameCatalog Catalog = new();

    public static TheoryData<EquipmentSlot> Slots => [.. Enum.GetValues<EquipmentSlot>()];

    [Theory]
    [MemberData(nameof(Slots))]
    public void ARareItemAlwaysHasASignatureStat(EquipmentSlot slot)
    {
        var affinity = Catalog.SlotAffinities.Get(slot);
        var lootGenerator = new LootGenerator(Catalog, new Random(5));
        var definitions = Catalog.Items.Where(item => item.Slot == slot);

        Assert.All(definitions, definition => Assert.All(
            CreateMany(lootGenerator, definition), item => Assert.Contains(item.Stats.Skip(1), roll => affinity.Includes(roll.Stat))));
    }

    [Theory]
    [InlineData(EquipmentSlot.Boots, StatType.Damage)]
    [InlineData(EquipmentSlot.Boots, StatType.AttackSpeed)]
    [InlineData(EquipmentSlot.Helmet, StatType.MoveSpeed)]
    [InlineData(EquipmentSlot.Armor, StatType.MoveSpeed)]
    [InlineData(EquipmentSlot.Ring, StatType.MoveSpeed)]
    [InlineData(EquipmentSlot.Weapon, StatType.MaximumMana)]
    [InlineData(EquipmentSlot.Shield, StatType.FireDamage)]
    public void AStatOutsideTheAffinityNeverRolls(EquipmentSlot slot, StatType stat)
    {
        Assert.DoesNotContain(Catalog.Affixes, affix => affix.Slots.Contains(slot) && affix.Range.Stat == stat);
    }

    [Fact]
    public void EveryItemHasEnoughVarietyToCraft()
    {
        var lootGenerator = new LootGenerator(Catalog, new Random(5));

        Assert.All(Catalog.Items, item => Assert.True(
            CountStats(lootGenerator.ListAvailableAffixes(item, Catalog.GetRarity("profane"), 30)) >= MinimumStatVariety, item.Id));
    }

    [Fact]
    public void ChaosKeepsTheAnchoredStatAndASignatureStat()
    {
        var lootGenerator = new LootGenerator(Catalog, new Random(9));
        var crafter = new EssenceCrafter(Catalog, lootGenerator, Catalog.Classes[0]);
        var affinity = Catalog.SlotAffinities.Get(EquipmentSlot.Boots);
        var boots = lootGenerator.Create(Catalog.GetItem("studded_boots"), Catalog.GetRarity("legendary"), ItemLevel);

        for (var useIndex = 0; useIndex < SamplesPerSlot; useIndex++)
        {
            var anchoredStat = boots.Stats[^1].Stat;
            boots = crafter.Apply(boots with { AnchoredStat = anchoredStat }, Catalog.GetEssence("chaos"))!;
            Assert.Contains(boots.Stats, roll => roll.Stat == anchoredStat);
            Assert.Contains(boots.Stats.Skip(1), roll => affinity.Includes(roll.Stat));
        }
    }

    private static List<ItemInstance> CreateMany(LootGenerator lootGenerator, ItemDefinition definition)
    {
        return Enumerable.Range(0, SamplesPerSlot)
            .Select(_ => lootGenerator.Create(definition, Catalog.GetRarity("rare"), ItemLevel))
            .ToList();
    }

    private static int CountStats(IEnumerable<AffixDefinition> affixes)
    {
        return affixes.Select(affix => affix.Range.Stat).Distinct().Count();
    }
}
