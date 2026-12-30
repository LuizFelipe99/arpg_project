using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Inspection;

namespace ArpgBase.Authority;

public sealed class HourlyLootPace(GameCatalog catalog, SaveLimits limits)
{
    private static readonly TimeSpan Duration = TimeSpan.FromHours(1);

    private readonly HashSet<string> _bossIds = catalog.Bosses.Select(boss => boss.EnemyId).ToHashSet();

    public bool Accepts(AccountLedger ledger, CollectLoot loot, DateTimeOffset now)
    {
        var hour = Advance(ledger, loot, now);
        var maximum = limits.Hourly;
        return hour.Kills <= maximum.Kills
            && hour.Bosses <= maximum.Bosses
            && hour.Treasures <= maximum.Treasures
            && hour.RiftCompletions <= maximum.RiftCompletions
            && hour.RiftBosses <= maximum.RiftBosses
            && hour.TormentedBosses <= maximum.TormentedBosses;
    }

    public RewardHour Advance(AccountLedger ledger, CollectLoot loot, DateTimeOffset now)
    {
        var current = ledger.RewardHour is { } knownHour && now - knownHour.StartedAt < Duration
            ? knownHour
            : new RewardHour(now);
        return loot.Sources.Aggregate(current, Count);
    }

    private RewardHour Count(RewardHour hour, LootSource source)
    {
        return source switch
        {
            KillLoot kill when _bossIds.Contains(kill.EnemyId) => hour with { Bosses = hour.Bosses + 1 },
            KillLoot => hour with { Kills = hour.Kills + 1 },
            BossLoot => hour with { Bosses = hour.Bosses + 1 },
            TreasureLoot => hour with { Treasures = hour.Treasures + 1 },
            RiftCompletionLoot => hour with { RiftCompletions = hour.RiftCompletions + 1 },
            RiftBossLoot { Place.Rift.IsTormented: true } => hour with { TormentedBosses = hour.TormentedBosses + 1 },
            RiftBossLoot => hour with { RiftBosses = hour.RiftBosses + 1 },
            _ => hour
        };
    }
}
