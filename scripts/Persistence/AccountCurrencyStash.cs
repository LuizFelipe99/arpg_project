using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Persistence;

public sealed class AccountCurrencyStash(string accountDirectory, GameCatalog catalog, Func<bool> saveCharacter)
{
    private readonly string _path = Path.Combine(accountDirectory, "stash_currencies.json");
    private readonly string _backupPath = Path.Combine(accountDirectory, "stash_currencies.backup.json");
    private CurrencyStashSave _save = new();

    public event Action? Changed;

    public int Count(string currencyId) => _save.Counts.GetValueOrDefault(currencyId);

    public void Reload(Character character)
    {
        var storedSave = SafeJsonFile.Read<CurrencyStashSave>(_path, _backupPath) ?? new CurrencyStashSave();
        _save = storedSave with
        {
            Counts = storedSave.Counts
                .Where(entry => catalog.FindCurrencyStackLimit(entry.Key) is not null && entry.Value > 0)
                .ToDictionary(entry => entry.Key, entry => entry.Value)
        };
        FinishPendingTransfers(character);
        Changed?.Invoke();
    }

    public StashTransferResult Deposit(Character character, string essenceId, int amount)
    {
        var movedAmount = Math.Min(amount, character.FindCurrencyPouch(essenceId).Count(essenceId));
        if (movedAmount <= 0)
        {
            return StashTransferResult.Failed;
        }

        return Transfer(character, essenceId, -movedAmount);
    }

    public StashTransferResult Withdraw(Character character, string essenceId, int amount)
    {
        if (catalog.FindCurrencyStackLimit(essenceId) is null)
        {
            return StashTransferResult.Failed;
        }

        var pouch = character.FindCurrencyPouch(essenceId);
        var movedAmount = Math.Min(Math.Min(amount, Count(essenceId)), pouch.CountRoom(essenceId));
        if (movedAmount > 0)
        {
            return Transfer(character, essenceId, movedAmount);
        }

        return Count(essenceId) == 0 ? StashTransferResult.Failed : StashTransferResult.DestinationFull;
    }

    private StashTransferResult Transfer(Character character, string essenceId, int characterChange)
    {
        var previousSave = _save;
        var transfer = new CurrencyTransfer(Guid.NewGuid(), character.Id, essenceId, characterChange);
        var counts = new Dictionary<string, int>(previousSave.Counts)
        {
            [essenceId] = Count(essenceId) - characterChange
        };
        var pendingSave = new CurrencyStashSave
        {
            Counts = counts,
            PendingTransfers = [.. previousSave.PendingTransfers, transfer]
        };
        if (!TryStore(pendingSave))
        {
            return StashTransferResult.Failed;
        }

        if (!character.TryApplyStashTransfer(transfer))
        {
            TryStore(previousSave);
            return StashTransferResult.Failed;
        }

        if (saveCharacter())
        {
            TryStore(_save with { PendingTransfers = previousSave.PendingTransfers });
        }

        return StashTransferResult.Completed;
    }

    private void FinishPendingTransfers(Character character)
    {
        var ownTransfers = _save.PendingTransfers.Where(pending => pending.CharacterId == character.Id).ToList();
        if (ownTransfers.Count == 0)
        {
            return;
        }

        var failedTransfers = ownTransfers.Where(pending => !character.TryApplyStashTransfer(pending)).ToList();
        var finishedTransfers = saveCharacter() ? ownTransfers : failedTransfers;
        TryStore(new CurrencyStashSave
        {
            Counts = RestoreCounts(failedTransfers),
            PendingTransfers = _save.PendingTransfers.Except(finishedTransfers).ToList()
        });
    }

    private Dictionary<string, int> RestoreCounts(IReadOnlyList<CurrencyTransfer> failedTransfers)
    {
        var counts = new Dictionary<string, int>(_save.Counts);
        foreach (var transfer in failedTransfers)
        {
            counts[transfer.EssenceId] = counts.GetValueOrDefault(transfer.EssenceId) + transfer.CharacterChange;
            GD.PushWarning($"Transferência de {transfer.EssenceId} desfeita: o personagem não pôde recebê-la.");
        }

        return counts;
    }

    private bool TryStore(CurrencyStashSave save)
    {
        var cleanSave = save with { Counts = save.Counts.Where(entry => entry.Value > 0).ToDictionary() };
        try
        {
            SafeJsonFile.Write(_path, _backupPath, cleanSave);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushError($"Não foi possível salvar as moedas do baú: {exception.Message}");
            return false;
        }

        _save = cleanSave;
        Changed?.Invoke();
        return true;
    }

    private sealed record CurrencyStashSave
    {
        public Dictionary<string, int> Counts { get; init; } = [];
        public List<CurrencyTransfer> PendingTransfers { get; init; } = [];
    }
}
