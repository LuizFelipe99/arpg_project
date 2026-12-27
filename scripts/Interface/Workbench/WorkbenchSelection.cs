using ArpgBase.Items;
using ArpgBase.Players;

namespace ArpgBase.Interface.Workbench;

public sealed class WorkbenchSelection(Character character)
{
    public event Action? Changed;

    public ItemInstance? Item { get; private set; }
    public ItemInstance? PreviousItem { get; private set; }

    public void Toggle(ItemInstance item) => Select(item.Id == Item?.Id ? null : item, null);

    public void ShowResult(ItemInstance previousItem, ItemInstance modifiedItem) => Select(modifiedItem, previousItem);

    public void Clear() => Select(null, null);

    public void ForgetResult()
    {
        PreviousItem = null;
    }

    public void Synchronize()
    {
        if (Item is not { } selectedItem || character.Inventory.Contains(selectedItem))
        {
            return;
        }

        Select(character.Inventory.FirstOrDefault(item => item.Id == selectedItem.Id), null);
    }

    private void Select(ItemInstance? item, ItemInstance? previousItem)
    {
        Item = item;
        PreviousItem = previousItem;
        Changed?.Invoke();
    }
}
