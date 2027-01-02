using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Items;
using ArpgBase.Players;
using ArpgBase.Rifts;
using ArpgBase.World;

namespace ArpgBase.Actions;

public sealed class LootRoller(GameCatalog catalog, LootGenerator lootGenerator, Random random)
{
    private const string ProfaneRarityId = "profane";
    private const string AscensionEssenceId = "ascension";

    private readonly RiftPlanner _riftPlanner = new(catalog);

    public LootBundle Roll(LootSource source, int characterLevel)
    {
        var bundle = new LootBundle();
        var site = FindSite(source.Place);
        switch (source)
        {
            case KillLoot kill when catalog.FindEnemy(kill.EnemyId) is { } enemy:
                RollKill(bundle, site, kill, enemy, characterLevel);
                break;
            case BossLoot boss when catalog.Bosses.Any(candidate => candidate.EnemyId == boss.EnemyId):
                RollBoss(bundle, site, boss);
                break;
            case TreasureLoot treasure:
                RollTreasure(bundle, site, treasure);
                break;
            case RiftCompletionLoot completion when source.Place.Rift is { } ticket:
                RollRiftCompletion(bundle, site, completion, ticket);
                break;
            case RiftBossLoot when source.Place.Rift is { } ticket && _riftPlanner.FindFightBoss(ticket) is { } fightBoss:
                RollRiftBoss(bundle, site, ticket, fightBoss);
                break;
        }

        return bundle;
    }

    private LootSite FindSite(LootPlace place)
    {
        var difficulty = place.Rift is { } ticket
            ? _riftPlanner.FindDifficulty(ticket, place.ZoneId)
            : catalog.GetDifficultyOrDefault(place.DifficultyId);
        return new LootSite(difficulty, place.Level, catalog.FindZone(place.ZoneId)?.Specialty, place);
    }

    private void RollKill(LootBundle bundle, LootSite site, KillLoot kill, EnemyDefinition enemy, int characterLevel)
    {
        var quality = kill.IsElite ? LootQuality.Elite : LootQuality.Normal;
        bundle.Experience = ExperienceRules.CalculateReward(enemy, site.Level, site.Difficulty, kill.IsElite)
            * catalog.ExperienceGap.CalculateRatio(characterLevel, site.Level);
        if (kill.IsElite || random.NextSingle() < enemy.DropChance)
        {
            bundle.Items.Add(new LootItem(lootGenerator.Generate(
                site.Level, quality, site.Difficulty.RarityBonus, site.Specialty)));
        }

        bundle.Potions.AddRange(catalog.Potions
            .Where(potion => random.NextSingle() < potion.DropChance)
            .Select(potion => potion.Type));
        RollEssences(bundle, quality);
        RollGem(bundle, quality);
        if (DropsGold(kill, enemy))
        {
            bundle.Gold.Add(catalog.Economy.CalculateGold(site.Level, FindGoldMultiplier(kill), random));
        }
    }

    private bool DropsGold(KillLoot kill, EnemyDefinition enemy)
    {
        return kill.IsBoss
            || kill.IsElite
            || (enemy.DropChance > 0f && random.NextSingle() < catalog.Economy.GoldDropChance);
    }

    private float FindGoldMultiplier(KillLoot kill)
    {
        if (kill.IsBoss)
        {
            return catalog.Economy.BossGoldMultiplier;
        }

        return kill.IsElite ? catalog.Economy.EliteGoldMultiplier : 1f;
    }

    private void RollBoss(LootBundle bundle, LootSite site, BossLoot boss)
    {
        AddSpreadItems(bundle, catalog.GetBoss(boss.EnemyId).RewardCount, () => lootGenerator.Generate(
            site.Level, LootQuality.Boss, site.Difficulty.RarityBonus));
        RollEssences(bundle, LootQuality.Boss);
        RollGem(bundle, LootQuality.Boss);
        RollUnique(bundle, site, boss.EnemyId);
        RollHeroic(bundle, site, boss.EnemyId);
        if (lootGenerator.GenerateBossBuildItem(boss.EnemyId, site.Level, site.Difficulty.RarityBonus) is { } buildItem)
        {
            bundle.Items.Add(new LootItem(buildItem, LootHighlight.Build));
        }

        AddFragments(bundle, site, boss.EnemyId);
    }

    private void RollUnique(LootBundle bundle, LootSite site, string bossEnemyId)
    {
        var bossUniques = catalog.FindBossUniques(bossEnemyId);
        var dropChance = catalog.UniqueRules.DropChance + FindUniqueChanceBonus(site.Place);
        if (bossUniques.Count == 0 || random.NextSingle() >= dropChance)
        {
            return;
        }

        var definition = bossUniques[random.Next(bossUniques.Count)];
        bundle.Items.Add(new LootItem(
            LootGenerator.CreateUnidentified(definition, catalog.UniqueRarity, site.Level), LootHighlight.Unique));
    }

    private void RollHeroic(LootBundle bundle, LootSite site, string bossEnemyId)
    {
        var bossHeroics = catalog.FindBossHeroics(bossEnemyId);
        var dropChance = catalog.UniqueRules.FindHeroicDropChance(
            FindDifficultyIndex(site.Difficulty), FindUniqueChanceBonus(site.Place));
        if (bossHeroics.Count == 0 || random.NextSingle() >= dropChance)
        {
            return;
        }

        var definition = bossHeroics[random.Next(bossHeroics.Count)];
        bundle.Items.Add(new LootItem(
            LootGenerator.CreateUnidentified(definition, catalog.HeroicRarity, site.Level), LootHighlight.Heroic));
    }

    private int FindDifficultyIndex(DifficultyDefinition difficulty)
    {
        var index = catalog.Difficulties.ToList().FindIndex(candidate => candidate.Id == difficulty.Id);
        return index < 0 ? catalog.Difficulties.Count - 1 : index;
    }

    private float FindUniqueChanceBonus(LootPlace place)
    {
        if (place.ZoneId is RiftZones.MapId or RiftZones.ArenaId)
        {
            return catalog.Rifts.UniqueChanceBonus;
        }

        return RiftZones.IsBossArena(place.ZoneId) && place.Rift?.IsTormented == true
            ? catalog.Torment.UniqueChanceBonus
            : 0f;
    }

    private void AddFragments(LootBundle bundle, LootSite site, string bossEnemyId)
    {
        if (catalog.FindBossUniques(bossEnemyId).Count == 0)
        {
            return;
        }

        bundle.FragmentBossId = bossEnemyId;
        bundle.FragmentCount = catalog.UniqueRules.CountFragments(FindDifficultyIndex(site.Difficulty));
    }

    private void RollTreasure(LootBundle bundle, LootSite site, TreasureLoot treasure)
    {
        AddSpreadItems(bundle, treasure.ItemCount, () => lootGenerator.Generate(
            site.Level,
            treasure.Quality,
            site.Difficulty.RarityBonus + treasure.ExtraRarityBonus,
            site.Specialty));
        for (var essenceRoll = 0; essenceRoll < treasure.EssenceRolls; essenceRoll++)
        {
            RollEssences(bundle, LootQuality.Boss);
        }

        RollGem(bundle, treasure.Quality);
        bundle.Gold.Add(catalog.Economy.CalculateGold(site.Level, treasure.GoldMultiplier, random));
    }

    private void RollRiftCompletion(LootBundle bundle, LootSite site, RiftCompletionLoot completion, RiftTicket ticket)
    {
        var reward = catalog.Rifts.CompletionReward;
        var itemCount = reward.ItemCount + (completion.IsInTime ? reward.BonusItemCountInTime : 0);
        RollTreasure(bundle, site, CreateTreasure(site.Place, reward) with { ItemCount = itemCount });
        var torment = catalog.Torment;
        if (ticket.Level < torment.MinimumRiftLevel
            || catalog.RiftBosses.Count == 0
            || random.NextSingle() >= torment.KeyDropChance)
        {
            return;
        }

        bundle.TormentKeyBossId = catalog.RiftBosses[random.Next(catalog.RiftBosses.Count)].Id;
    }

    private void RollRiftBoss(LootBundle bundle, LootSite site, RiftTicket ticket, RiftBossDefinition boss)
    {
        var torment = catalog.Torment;
        RollTreasure(bundle, site, CreateTreasure(
            site.Place, ticket.Mode == RiftFightMode.Torment ? torment.Reward : boss.Reward));
        bundle.CurrencyIds.AddRange(catalog.Essences
            .Where(essence => random.NextSingle() < essence.RiftBossDropChance)
            .Select(essence => essence.Id));
        if (!ticket.IsTormented)
        {
            return;
        }

        var isFinal = ticket.Mode == RiftFightMode.Final;
        if (random.NextSingle() < (isFinal ? 1f : torment.ProfaneDropChance))
        {
            bundle.Items.Add(new LootItem(
                lootGenerator.GenerateWithRarity(site.Level, catalog.GetRarity(ProfaneRarityId)), LootHighlight.Profane));
        }

        if (catalog.FindEssence(AscensionEssenceId) is not null)
        {
            bundle.CurrencyIds.AddRange(Enumerable.Repeat(
                AscensionEssenceId, isFinal ? torment.FinalAscensionEssenceCount : torment.AscensionEssenceCount));
        }
    }

    private static TreasureLoot CreateTreasure(LootPlace place, RiftReward reward)
    {
        return new TreasureLoot(
            place, reward.ItemCount, reward.Quality, reward.GoldMultiplier, reward.EssenceRolls, 0f);
    }

    private static void AddSpreadItems(LootBundle bundle, int itemCount, Func<ItemInstance> createItem)
    {
        for (var itemIndex = 0; itemIndex < itemCount; itemIndex++)
        {
            bundle.Items.Add(new LootItem(createItem(), LootHighlight.None, itemIndex, itemCount));
        }
    }

    private void RollEssences(LootBundle bundle, LootQuality quality)
    {
        bundle.CurrencyIds.AddRange(catalog.Essences
            .Where(essence => random.NextSingle() < essence.GetDropChance(quality))
            .Select(essence => essence.Id));
    }

    private void RollGem(LootBundle bundle, LootQuality quality)
    {
        if (random.NextSingle() < catalog.GemRules.GetDropChance(quality))
        {
            bundle.CurrencyIds.Add(lootGenerator.RollGem().Id);
        }
    }

    private sealed record LootSite(DifficultyDefinition Difficulty, int Level, LootSpecialty? Specialty, LootPlace Place);
}
