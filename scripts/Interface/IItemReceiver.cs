using ArpgBase.Items;

namespace ArpgBase.Interface;

public interface IItemReceiver
{
    event Action? ReservationsChanged;

    bool IsReceiving { get; }
    string InventoryHint { get; }

    bool Reserves(ItemInstance item);

    bool RefusesLockedItems => false;

    void Receive(ItemInstance item);

    void QuickReceive(ItemInstance item) => Receive(item);
}
