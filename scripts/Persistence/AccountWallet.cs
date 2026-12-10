using Godot;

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
        Gold = Math.Max(0L, SafeJsonFile.Read<WalletSave>(_path, _backupPath)?.Gold ?? 0L);
    }

    public event Action? Changed;

    public long Gold { get; private set; }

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
            SafeJsonFile.Write(_path, _backupPath, new WalletSave(Gold));
            _hasPendingChanges = false;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushError($"Não foi possível salvar o ouro: {exception.Message}");
            return false;
        }
    }

    private sealed record WalletSave(long Gold);
}
