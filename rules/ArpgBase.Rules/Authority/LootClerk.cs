using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Inspection;
using ArpgBase.Items;
using ArpgBase.Rifts;

namespace ArpgBase.Authority;

public sealed class LootClerk(GameCatalog catalog, SaveLimits limits)
{
    private static readonly TimeSpan PaceDuration = TimeSpan.FromMinutes(1);

    private readonly RiftPlanner _riftPlanner = new(catalog);
    private readonly HourlyLootPace _hourlyPace = new(catalog, limits);

    public CollectLoot? Correct(CollectLoot loot)
    {
        if (loot.Sources is null || loot.Sources.Count is 0 || loot.Sources.Count > limits.LootSourcesPerRequest)
        {
            return null;
        }

        var sources = loot.Sources.Select(Correct).ToList();
        return sources.Contains(null) ? null : new CollectLoot(sources!);
    }

    public bool IsWithinPace(AccountLedger ledger, CollectLoot loot, DateTimeOffset now)
    {
        var pace = FindPace(ledger, now);
        var killCount = CountKills(loot);
        return pace.Kills + killCount <= limits.MaximumKillsPerMinute
            && pace.Rewards + loot.Sources.Count - killCount <= limits.MaximumRewardsPerMinute
            && _hourlyPace.Accepts(ledger, loot, now);
    }

    public (AccountLedger Ledger, string? Warning) Register(AccountLedger ledger, CollectLoot loot, ActionOutcome outcome, DateTimeOffset now)
    {
        var items = outcome.Loot.SelectMany(bundle => bundle.Items).Select(lootItem => lootItem.Item).ToList();
        var gold = outcome.Loot.Sum(bundle => bundle.Gold.Sum());
        var currencies = new Dictionary<string, int>(ledger.LooseCurrencies);
        foreach (var currencyId in outcome.Loot.SelectMany(bundle => bundle.CurrencyIds))
        {
            currencies[currencyId] = currencies.GetValueOrDefault(currencyId) + 1;
        }

        var pace = FindPace(ledger, now);
        var killCount = CountKills(loot);
        pace = pace with
        {
            Kills = pace.Kills + killCount,
            Rewards = pace.Rewards + loot.Sources.Count - killCount,
            Items = pace.Items + items.Count,
            Gold = pace.Gold + gold
        };
        var warning = pace.IsReported ? null : FindPaceProblem(pace);
        var updatedLedger = ledger with
        {
            LooseItems = ledger.LooseItems.Concat(items).TakeLast(limits.LooseItemCapacity).ToList(),
            LooseCurrencies = currencies,
            LooseGold = ledger.LooseGold + gold,
            Pace = pace with { IsReported = pace.IsReported || warning is not null },
            RewardHour = _hourlyPace.Advance(ledger, loot, now)
        };
        return (updatedLedger, warning);
    }

    private static PaceWindow FindPace(AccountLedger ledger, DateTimeOffset now)
    {
        return ledger.Pace is { } current && now - current.StartedAt < PaceDuration ? current : new PaceWindow(now);
    }

    private static int CountKills(CollectLoot loot) => loot.Sources.Count(source => source is KillLoot);

    private string? FindPaceProblem(PaceWindow pace)
    {
        var isUnsuspicious = pace.Kills <= limits.UnsuspiciousKillsPerMinute
            && pace.Items <= limits.UnsuspiciousItemsPerMinute
            && pace.Gold <= limits.UnsuspiciousGoldPerMinute;
        return isUnsuspicious ? null : $"{pace.Kills} abates, {pace.Items} itens e {pace.Gold} de ouro em um minuto";
    }

    private LootSource? Correct(LootSource? source)
    {
        if (source?.Place is null || CorrectPlace(source.Place) is not { } place)
        {
            return null;
        }

        return source switch
        {
            KillLoot kill when catalog.FindEnemy(kill.EnemyId ?? string.Empty) is not null =>
                kill with { Place = place, IsBoss = kill.IsBoss && IsBoss(kill.EnemyId!) },
            BossLoot boss when IsBoss(boss.EnemyId) => boss with { Place = place },
            TreasureLoot treasure when Enum.IsDefined(treasure.Quality) => treasure with
            {
                Place = place,
                ItemCount = Math.Clamp(treasure.ItemCount, 0, limits.MaximumTreasureItems),
                GoldMultiplier = Limit(treasure.GoldMultiplier, limits.MaximumTreasureGoldMultiplier),
                EssenceRolls = Math.Clamp(treasure.EssenceRolls, 0, limits.MaximumEssenceRolls),
                ExtraRarityBonus = Limit(treasure.ExtraRarityBonus, limits.MaximumExtraRarityBonus)
            },
            RiftCompletionLoot completion when place.ZoneId == RiftZones.ArenaId => completion with { Place = place },
            RiftBossLoot boss when RiftZones.IsBossArena(place.ZoneId) => boss with { Place = place },
            _ => null
        };
    }

    private LootPlace? CorrectPlace(LootPlace place)
    {
        if (place.ZoneId is RiftZones.MapId or RiftZones.ArenaId or RiftZones.BossArenaId)
        {
            return place.Rift is { Level: > 0 } ticket
                && ticket.Level <= limits.MaximumRiftLevel
                && Enum.IsDefined(ticket.Mode)
                    ? place with { Level = _riftPlanner.FindMonsterLevel(ticket, place.ZoneId) }
                    : null;
        }

        var difficulty = catalog.Difficulties.FirstOrDefault(candidate => candidate.Id == place.DifficultyId);
        return difficulty is null || catalog.FindZone(place.ZoneId ?? string.Empty) is not { } zone
            ? null
            : place with { Level = difficulty.GetLevel(zone), Rift = null };
    }

    private bool IsBoss(string enemyId) => catalog.Bosses.Any(boss => boss.EnemyId == enemyId);

    private static float Limit(float value, float maximum) => float.IsFinite(value) ? Math.Clamp(value, 0f, maximum) : 0f;
}
