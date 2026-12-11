using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class InventoryPanel : PanelContainer
{
    private const string EquipHint = "Clique: equipar ou remover   •   Botão direito: jogar no chão";
    private const string OtherClassHint = "Item de outra classe. Guarde no baú ou troque com um amigo.";
    private const string FullInventoryHint = "Libere espaço no inventário para trocar este item.";

    private static readonly Vector2 InventorySlotSize = new(48f, 48f);
    private static readonly Color HintColor = new(1f, 1f, 1f, 0.6f);
    private static readonly Color WarningColor = new(1f, 0.48f, 0.42f);

    private static readonly EquipmentSlotLayout[] EquipmentLayouts =
    [
        new(EquipmentSlot.Weapon, new Rect2(24f, 60f, 92f, 140f), "wand_fire"),
        new(EquipmentSlot.Shield, new Rect2(312f, 60f, 92f, 140f), "shield"),
        new(EquipmentSlot.Helmet, new Rect2(182f, 6f, 64f, 64f), "helmet"),
        new(EquipmentSlot.Armor, new Rect2(174f, 76f, 80f, 80f), "armor"),
        new(EquipmentSlot.Belt, new Rect2(174f, 162f, 80f, 42f), "belt_leather"),
        new(EquipmentSlot.Pants, new Rect2(144f, 210f, 64f, 62f), "pants"),
        new(EquipmentSlot.Boots, new Rect2(220f, 210f, 64f, 62f), "boots"),
        new(EquipmentSlot.Ring, new Rect2(124f, 20f, 48f, 48f), "ring"),
        new(EquipmentSlot.Amulet, new Rect2(256f, 20f, 48f, 48f), "amulet")
    ];

    private readonly Dictionary<EquipmentSlot, ItemSlotButton> _equipmentButtons = [];
    private readonly List<ItemSlotButton> _inventoryButtons = [];

    [Export] private Control _equipmentArea = null!;
    [Export] private GridContainer _inventoryGrid = null!;
    [Export] private Label _capacityLabel = null!;
    [Export] private Label _goldLabel = null!;
    [Export] private EssenceCounterRow _essenceRow = null!;
    [Export] private Label _attackLabel = null!;
    [Export] private Label _defenseLabel = null!;
    [Export] private Label _hintLabel = null!;
    [Export] private Button _sortButton = null!;
    [Export] private Button _closeButton = null!;

    private Character _character = null!;
    private GameCatalog _catalog = null!;
    private AccountWallet _wallet = null!;
    private IReadOnlyList<IItemReceiver> _itemReceivers = [];

    private IItemReceiver? ActiveReceiver => _itemReceivers.FirstOrDefault(receiver => receiver.IsReceiving);

    public void Initialize(
        Character character,
        GameCatalog catalog,
        AccountWallet wallet,
        IReadOnlyList<IItemReceiver> itemReceivers,
        ItemTooltip tooltip)
    {
        _character = character;
        _catalog = catalog;
        _wallet = wallet;
        _itemReceivers = itemReceivers;
        CreateEquipmentButtons(tooltip);
        CreateInventoryButtons(tooltip);
        _essenceRow.Initialize("Essências", catalog.Essences);
        _essenceRow.EssenceClicked += SendEssence;
        _sortButton.Pressed += character.SortInventory;
        _closeButton.Pressed += () => Visible = false;
        character.Changed += RefreshWhenVisible;
        wallet.Changed += RefreshWhenVisible;
        VisibilityChanged += RefreshWhenVisible;
        foreach (var receiver in itemReceivers)
        {
            receiver.ReservationsChanged += RefreshWhenVisible;
        }
    }

    private void CreateEquipmentButtons(ItemTooltip tooltip)
    {
        foreach (var layout in EquipmentLayouts)
        {
            var slotButton = new ItemSlotButton();
            slotButton.Initialize(layout.Area.Size, $"res://assets/items/{layout.GhostIcon}.png");
            slotButton.Position = layout.Area.Position;
            slotButton.PrimaryClicked += _ => _character.Unequip(layout.Slot);
            slotButton.Hovered += tooltip.Track;
            _equipmentButtons[layout.Slot] = slotButton;
            _equipmentArea.AddChild(slotButton);
        }
    }

    private void CreateInventoryButtons(ItemTooltip tooltip)
    {
        for (var buttonIndex = 0; buttonIndex < Character.InventoryCapacity; buttonIndex++)
        {
            var inventoryButton = new ItemSlotButton();
            inventoryButton.Initialize(InventorySlotSize);
            inventoryButton.PrimaryClicked += Activate;
            inventoryButton.SecondaryClicked += DropOnGround;
            inventoryButton.Hovered += tooltip.Track;
            _inventoryButtons.Add(inventoryButton);
            _inventoryGrid.AddChild(inventoryButton);
        }
    }

    private void Activate(ItemInstance item)
    {
        if (ActiveReceiver is { } receiver)
        {
            receiver.Receive(item);
            return;
        }

        if (_character.TryEquip(item))
        {
            return;
        }

        ShowHint(_character.CanUse(item) ? FullInventoryHint : OtherClassHint, WarningColor);
    }

    private void DropOnGround(ItemInstance item)
    {
        if (ActiveReceiver is not null)
        {
            return;
        }

        _character.Drop(item);
    }

    private void SendEssence(EssenceDefinition essence, bool isMovingAll)
    {
        if (ActiveReceiver is not IEssenceReceiver essenceReceiver)
        {
            return;
        }

        essenceReceiver.ReceiveEssence(essence, isMovingAll);
    }

    private void RefreshWhenVisible()
    {
        if (!Visible)
        {
            return;
        }

        var receiver = ActiveReceiver;
        RefreshEquipment();
        for (var buttonIndex = 0; buttonIndex < _inventoryButtons.Count; buttonIndex++)
        {
            var item = _character.Inventory.ElementAtOrDefault(buttonIndex);
            var isReserved = item is not null && receiver?.Reserves(item) == true;
            _inventoryButtons[buttonIndex].Display(item, _catalog, isReserved);
        }

        _capacityLabel.Text = $"Mochila  {_character.Inventory.Count}/{Character.InventoryCapacity}";
        _goldLabel.Text = $"Ouro  {_wallet.Gold:N0}";
        _essenceRow.Display(_character.Essences.Count, (receiver as IEssenceReceiver)?.EssenceHint ?? string.Empty);
        ShowHint(receiver?.InventoryHint ?? EquipHint, HintColor);
        RefreshStats();
    }

    private void RefreshEquipment()
    {
        foreach (var (slot, slotButton) in _equipmentButtons)
        {
            slotButton.Display(_character.Equipment.GetValueOrDefault(slot), _catalog);
        }

        if (_character.EquippedWeapon is not { IsTwoHanded: true } twoHandedWeapon)
        {
            return;
        }

        _equipmentButtons[EquipmentSlot.Shield].DisplayOccupiedBy(twoHandedWeapon);
    }

    private void RefreshStats()
    {
        var stats = _character.Stats;
        _attackLabel.Text = $"Dano  {stats.Damage:0}\n"
            + $"{SpeedTexts.DescribeShortRate(stats.SpeedStat)}  {stats.AttacksPerSecond:0.0}\n"
            + $"Crítico  {stats.CriticalChance * 100f:0.#}%";
        _defenseLabel.Text = $"Vida  {stats.MaximumHealth:0}\n"
            + $"Armadura  {stats.Armor:0}\n"
            + $"Bloqueio  {stats.BlockChance * 100f:0.#}%";
    }

    private void ShowHint(string hint, Color color)
    {
        _hintLabel.Text = hint;
        _hintLabel.Modulate = color;
    }

    private sealed record EquipmentSlotLayout(EquipmentSlot Slot, Rect2 Area, string GhostIcon);
}
