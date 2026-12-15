using ArpgBase.Items;

namespace ArpgBase.Interface;

public interface IEssenceReceiver
{
    string EssenceHint { get; }

    void ReceiveEssence(EssenceDefinition essence, bool isMovingAll);
}
