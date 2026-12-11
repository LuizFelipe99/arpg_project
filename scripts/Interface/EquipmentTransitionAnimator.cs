using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public sealed class EquipmentTransitionAnimator(
    ItemFlightLayer flightLayer,
    IReadOnlyDictionary<EquipmentSlot, ItemSlotButton> equipmentButtons,
    IReadOnlyList<ItemSlotButton> inventoryButtons,
    Control inventoryViewport,
    GameCatalog catalog)
{
    public void AnimateEquip(ItemDeparture equippedItem, IReadOnlyList<ItemDeparture> replacedItems)
    {
        var equipmentSlot = catalog.GetItem(equippedItem.Item.DefinitionId).Slot;
        var destinationButton = equipmentButtons[equipmentSlot];
        Fly(equippedItem, destinationButton, destinationButton.GetGlobalIconRect());
        foreach (var replacedItem in replacedItems)
        {
            AnimateReturnToInventory(replacedItem);
        }
    }

    public void AnimateReturnToInventory(ItemDeparture departingItem)
    {
        var destinationButton = inventoryButtons.FirstOrDefault(button => button.Item == departingItem.Item);
        if (destinationButton is null)
        {
            return;
        }

        Fly(departingItem, destinationButton, KeepInsideInventoryView(destinationButton.GetGlobalIconRect()));
    }

    private void Fly(ItemDeparture departingItem, ItemSlotButton destinationButton, Rect2 destination)
    {
        var item = departingItem.Item;
        var icon = GD.Load<Texture2D>(catalog.GetItem(item.DefinitionId).IconPath);
        destinationButton.Conceal(item);
        destinationButton.Glow(Color.FromHtml(catalog.GetRarity(item.RarityId).ColorHex));
        flightLayer.Launch(icon, departingItem.Origin, destination, () => destinationButton.Reveal(item));
    }

    private Rect2 KeepInsideInventoryView(Rect2 destination)
    {
        var visibleArea = inventoryViewport.GetGlobalRect();
        var lastVisiblePosition = visibleArea.End - destination.Size;
        return destination with { Position = destination.Position.Clamp(visibleArea.Position, lastVisiblePosition) };
    }
}
