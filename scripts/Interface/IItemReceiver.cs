using ArpgBase.Items;

namespace ArpgBase.Interface;

public interface IItemReceiver
{
    event Action? ReservationsChanged;

    bool IsReceiving { get; }
    string InventoryHint { get; }

    bool Reserves(ItemInstance item);

    void Receive(ItemInstance item);
}
