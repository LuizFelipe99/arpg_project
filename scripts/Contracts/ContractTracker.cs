using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.Players;

namespace ArpgBase.Contracts;

public sealed class ContractTracker(GameCatalog catalog, Character character, AccountWallet wallet)
{
    private readonly ContractBoard _board = new(catalog);
    private IReadOnlyList<WeeklyContract> _contracts = [];
    private int _weekKey;

    public event Action? Changed;
    public event Action<WeeklyContract>? ContractCompleted;

    public IReadOnlyList<WeeklyContract> Contracts
    {
        get
        {
            RefreshWeek();
            return _contracts;
        }
    }

    public ContractProgress Progress => character.Contracts;

    public void RefreshWeek()
    {
        var weekKey = ContractWeek.FindCurrentKey();
        if (weekKey == _weekKey)
        {
            return;
        }

        _weekKey = weekKey;
        _contracts = _board.CreateWeek(weekKey);
        character.Contracts.StartWeek(weekKey);
        Changed?.Invoke();
    }

    public void RecordRiftCompleted(int riftLevel, int deathCount)
    {
        Advance(contract => contract.Kind == ContractKind.RiftWithoutDeath && deathCount == 0 && riftLevel >= contract.Amount);
    }

    public void RecordStrongbox(string? rarityId)
    {
        var rarityRank = FindRarityRank(rarityId);
        Advance(contract => contract.Kind == ContractKind.OpenStrongboxes && rarityRank >= FindRarityRank(contract.Option));
    }

    public void RecordMechanic()
    {
        Advance(contract => contract.Kind == ContractKind.CompleteMechanics);
    }

    public void RecordRiftBoss(string bossId, float fightSeconds)
    {
        Advance(contract =>
            contract.Kind == ContractKind.RiftBossInTime && contract.Option == bossId && fightSeconds <= contract.Amount);
    }

    public void RecordLair(int act, string difficultyId)
    {
        Advance(contract =>
            contract.Kind == ContractKind.LairOnDifficulty && contract.Amount == act && contract.Option == difficultyId);
    }

    public void RecordElite()
    {
        Advance(contract => contract.Kind == ContractKind.KillElites);
    }

    private void Advance(Func<WeeklyContract, bool> matches)
    {
        var matchingContracts = Contracts.Where(matches).ToList();
        foreach (var contract in matchingContracts)
        {
            if (!character.Contracts.Advance(contract, 1))
            {
                continue;
            }

            wallet.EarnHunterMarks(contract.Marks);
            ContractCompleted?.Invoke(contract);
        }

        if (matchingContracts.Count > 0)
        {
            Changed?.Invoke();
        }
    }

    private int FindRarityRank(string? rarityId)
    {
        for (var rarityIndex = 0; rarityIndex < catalog.Rarities.Count; rarityIndex++)
        {
            if (catalog.Rarities[rarityIndex].Id == rarityId)
            {
                return rarityIndex;
            }
        }

        return -1;
    }
}
