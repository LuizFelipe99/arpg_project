using ArpgBase.Actions;
using ArpgBase.Contracts;
using ArpgBase.Core;
using ArpgBase.Inspection;
using ArpgBase.Rifts;
using ArpgBase.World;

namespace ArpgBase.Authority;

public sealed class ContractWitness(GameCatalog catalog, SaveLimits limits)
{
    private readonly ContractBoard _board = new(catalog);
    private readonly RiftPlanner _riftPlanner = new(catalog);

    private ContractWeekPlan _plan = new(0, []);

    public static string CreateWeekPrefix(int weekKey) => $"{weekKey}:";

    public static string CreateKey(int weekKey, Guid characterId, string contractId)
    {
        return $"{CreateWeekPrefix(weekKey)}{characterId:N}:{contractId}";
    }

    public AccountLedger Record(AccountLedger ledger, Guid characterId, CollectLoot loot, DateTimeOffset now)
    {
        var weekKey = ContractWeek.FindKey(now.UtcDateTime);
        var weekPrefix = CreateWeekPrefix(weekKey);
        var deeds = ledger.ContractDeeds
            .Where(entry => entry.Key.StartsWith(weekPrefix, StringComparison.Ordinal))
            .ToDictionary(entry => entry.Key, entry => entry.Value);
        foreach (var contract in ListContracts(weekKey))
        {
            var deedCount = loot.Sources.Count(source => Proves(contract, source));
            if (deedCount == 0)
            {
                continue;
            }

            var key = CreateKey(weekKey, characterId, contract.Id);
            deeds[key] = Math.Min(contract.RequiredProgress, deeds.GetValueOrDefault(key) + deedCount);
        }

        return ledger with { ContractDeeds = deeds };
    }

    public bool HasProof(AccountLedger ledger, Guid characterId, string contractId, DateTimeOffset now)
    {
        var weekKey = ContractWeek.FindKey(now.UtcDateTime);
        if (weekKey < limits.ContractProofStartWeek)
        {
            return true;
        }

        var contract = ListContracts(weekKey).FirstOrDefault(candidate => candidate.Id == contractId);
        return contract is not null
            && ledger.ContractDeeds.GetValueOrDefault(CreateKey(weekKey, characterId, contractId)) >= contract.RequiredProgress;
    }

    private IReadOnlyList<WeeklyContract> ListContracts(int weekKey)
    {
        var plan = _plan;
        if (plan.WeekKey == weekKey)
        {
            return plan.Contracts;
        }

        var contracts = _board.CreateWeek(weekKey);
        _plan = new ContractWeekPlan(weekKey, contracts);
        return contracts;
    }

    private bool Proves(WeeklyContract contract, LootSource source)
    {
        return contract.Kind switch
        {
            ContractKind.KillElites => source is KillLoot { IsElite: true },
            ContractKind.OpenStrongboxes => source is TreasureLoot,
            ContractKind.CompleteMechanics => source is TreasureLoot or KillLoot,
            ContractKind.RiftWithoutDeath => source is RiftCompletionLoot { Place.Rift: { } ticket } && ticket.Level >= contract.Amount,
            ContractKind.RiftBossInTime => source is RiftBossLoot { Place.Rift: { } fight }
                && _riftPlanner.FindFightBoss(fight)?.Id == contract.Option,
            ContractKind.LairOnDifficulty => source is BossLoot { Place: var place } && IsLairOf(contract, place),
            _ => false
        };
    }

    private bool IsLairOf(WeeklyContract contract, LootPlace place)
    {
        return place.DifficultyId == contract.Option
            && catalog.FindZone(place.ZoneId) is { Kind: ZoneKind.Boss } lair
            && lair.Act == contract.Amount;
    }

    private sealed record ContractWeekPlan(int WeekKey, IReadOnlyList<WeeklyContract> Contracts);
}
