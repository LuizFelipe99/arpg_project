namespace ArpgBase.Interface;

public interface ICurrencyReceiver
{
    bool IsReceiving { get; }
    string CurrencyHint { get; }

    void ReceiveCurrency(string currencyId, bool isMovingAll);
}
