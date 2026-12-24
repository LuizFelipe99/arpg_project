using ArpgBase.Core;

namespace ArpgBase.Persistence;

public sealed class AccountWallet
{
    private readonly ISaveStore _saves;
    private bool _hasPendingChanges;

    public AccountWallet(ISaveStore saves)
    {
        _saves = saves;
        var save = saves.Read<WalletSave>(AccountDocument.Wallet);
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

    public void ApplyChange(long gold, long hunterMarks)
    {
        if (gold == 0L && hunterMarks == 0L)
        {
            return;
        }

        HunterMarks = Math.Max(0L, HunterMarks + hunterMarks);
        SetGold(Math.Max(0L, Gold + gold));
        TrySavePendingChanges();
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
            _saves.Write(AccountDocument.Wallet, new WalletSave(Gold, HunterMarks));
            _hasPendingChanges = false;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GameLog.ReportError($"Não foi possível salvar o ouro: {exception.Message}");
            return false;
        }
    }
}
