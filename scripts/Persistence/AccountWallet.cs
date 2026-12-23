using ArpgBase.Core;

namespace ArpgBase.Persistence;

public sealed class AccountWallet
{
    private readonly string _path;
    private readonly string _backupPath;
    private bool _hasPendingChanges;

    public AccountWallet(string accountDirectory)
    {
        _path = Path.Combine(accountDirectory, "wallet.json");
        _backupPath = Path.Combine(accountDirectory, "wallet.backup.json");
        var save = SafeJsonFile.Read<WalletSave>(_path, _backupPath);
        Gold = Math.Max(0L, save?.Gold ?? 0L);
        HunterMarks = Math.Max(0L, save?.HunterMarks ?? 0L);
    }

    public event Action? Changed;

    public long Gold { get; private set; }
    public long HunterMarks { get; private set; }

    public void EarnHunterMarks(long amount)
    {
        HunterMarks += Math.Max(0L, amount);
        _hasPendingChanges = true;
        Changed?.Invoke();
        TrySavePendingChanges();
    }

    public bool TrySpendHunterMarks(long amount)
    {
        if (amount < 0L || HunterMarks < amount)
        {
            return false;
        }

        HunterMarks -= amount;
        _hasPendingChanges = true;
        if (TrySavePendingChanges())
        {
            Changed?.Invoke();
            return true;
        }

        HunterMarks += amount;
        return false;
    }

    public void Earn(long amount)
    {
        SetGold(Gold + amount);
    }

    public bool TryExchange(long amount)
    {
        if (Gold + amount < 0L)
        {
            return false;
        }

        SetGold(Gold + amount);
        if (TrySavePendingChanges())
        {
            return true;
        }

        SetGold(Gold - amount);
        return false;
    }

    public void SavePendingChanges()
    {
        TrySavePendingChanges();
    }

    private void SetGold(long gold)
    {
        Gold = gold;
        _hasPendingChanges = true;
        Changed?.Invoke();
    }

    private bool TrySavePendingChanges()
    {
        if (!_hasPendingChanges)
        {
            return true;
        }

        try
        {
            SafeJsonFile.Write(_path, _backupPath, new WalletSave(Gold, HunterMarks));
            _hasPendingChanges = false;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GameLog.ReportError($"Não foi possível salvar o ouro: {exception.Message}");
            return false;
        }
    }

    private sealed record WalletSave(long Gold, long HunterMarks = 0L);
}
