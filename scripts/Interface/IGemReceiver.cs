namespace ArpgBase.Interface;

public interface IGemReceiver
{
    bool IsReceiving { get; }
    string GemHint { get; }

    void ReceiveAllGems();
}
