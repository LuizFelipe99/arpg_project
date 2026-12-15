using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Interface;

public partial class InventoryPanel : PanelContainer
{
    private const string EquipHint = "Clique ou botão direito: equipar ou usar";
    private const string ReceiverEquipHint = "Botão direito: equipar ou usar";
    private const string ShortcutsHint =
        "Ctrl + botão direito: jogar no chão   •   Shift + botão direito: travar   •   Alt: faixas";
    private const string GemSummaryIconPath = "res://assets/gems/gem_ruby_2.png";
    private const string LockedHint = "Item travado. Shift + botão direito destrava.";
    private const string OtherClassHint = "Item de outra classe. Guarde no baú ou troque com um amigo.";
    private const string FullInventoryHint = "Libere espaço no inventário para trocar este item.";
    private const float AlmostFullRatio = 0.9f;
    private const string NoRoomToUnequipHint = "Libere espaço no inventário para remover este item.";

    private static readonly Vector2 InventorySlotSize = new(48f, 48f);
    private static readonly Color HintColor = new(1f, 1f, 1f, 0.6f);
    private static readonly Color WarningColor = new(1f, 0.48f, 0.42f);
    private static readonly Color CapacityColor = new(0.94f, 0.81f, 0.53f);

    private static readonly Vector2[] WeaponSetTabPositions = [new(24f, 36f), new(312f, 36f)];

    private static readonly Dictionary<PotionType, Vector2> PotionCounterPositions = new()
    {
        [PotionType.Health] = new Vector2(124f, 112f),
        [PotionType.Mana] = new Vector2(258f, 112f)
    };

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
    private readonly List<PotionCounter> _potionCounters = [];
    private readonly List<WeaponSetTabs> _weaponSetTabs = [];
    private readonly Button _gemSummaryButton = new();

    [Export] private Control _equipmentArea = null!;
    [Export] private GridContainer _inventoryGrid = null!;
    [Export] private Label _capacityLabel = null!;
    [Export] private Label _goldLabel = null!;
    [Export] private EssenceCounterRow _essenceRow = null!;

    private readonly PotionBeltRow _potionBeltRow = new();
    [Export] private Label _attackLabel = null!;
    [Export] private Label _defenseLabel = null!;
    [Export] private Label _hintLabel = null!;
    [Export] private Button _sortButton = null!;
    [Export] private Button _closeButton = null!;

    private Character _character = null!;
    private GameCatalog _catalog = null!;
    private AccountWallet _wallet = null!;
    private IReadOnlyList<IItemReceiver> _itemReceivers = [];
    private ItemFlightLayer _flightLayer = null!;
    private EquipmentTransitionAnimator _transitionAnimator = null!;
    private StatReadout _attackReadout = null!;
    private StatReadout _defenseReadout = null!;
    private DamageEstimator _damageEstimator = null!;
    private ItemSearchQuery _searchQuery = null!;
    private ItemSearch _itemSearch = null!;

    private IItemReceiver? ActiveReceiver => _itemReceivers.FirstOrDefault(receiver => receiver.IsReceiving);

    public void Initialize(
        Character character,
        GameCatalog catalog,
        AccountWallet wallet,
        IReadOnlyList<IItemReceiver> itemReceivers,
        ItemSearchQuery searchQuery,
        ItemTooltip tooltip)
    {
        _searchQuery = searchQuery;
        _itemSearch = new ItemSearch(catalog);
        _hintLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _character = character;
        _catalog = catalog;
        _wallet = wallet;
        _itemReceivers = itemReceivers;
        CreateSilhouette();
        CreateEquipmentButtons(tooltip);
        CreateInventoryButtons(tooltip);
        CreateTransitionEffects();
        CreatePotionCounters();
        CreateWeaponSetTabs();
        _damageEstimator = new DamageEstimator(catalog, character);
        _essenceRow.Initialize(string.Empty, catalog.Essences);
        MoveGoldToCurrencyRow();
        CreateGemSummary();
        _essenceRow.EssenceClicked += SendEssence;
        AddPotionBeltRow(character, catalog);
        _sortButton.Pressed += character.SortInventory;
        _closeButton.Pressed += () => Visible = false;
        character.Changed += RefreshWhenVisible;
        wallet.Changed += RefreshWhenVisible;
        searchQuery.Changed += RefreshWhenVisible;
        VisibilityChanged += HandleVisibilityChanged;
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
            slotButton.PrimaryClicked += item => Unequip(layout.Slot, item);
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
            inventoryButton.PrimaryClicked += item => Activate(inventoryButton, item);
            inventoryButton.QuickMoveClicked += item => QuickMove(inventoryButton, item);
            inventoryButton.LockToggleClicked += _character.ToggleLock;
            inventoryButton.SecondaryClicked += item => Equip(inventoryButton, item);
            inventoryButton.DiscardClicked += item => DropOnGround(inventoryButton, item);
            inventoryButton.Hovered += tooltip.Track;
            _inventoryButtons.Add(inventoryButton);
            _inventoryGrid.AddChild(inventoryButton);
        }
    }

    private void CreateSilhouette()
    {
        var silhouette = new EquipmentSilhouette();
        _equipmentArea.AddChild(silhouette);
        _equipmentArea.MoveChild(silhouette, 0);
    }

    private void CreatePotionCounters()
    {
        foreach (var (potionType, position) in PotionCounterPositions)
        {
            var potionCounter = new PotionCounter { Position = position };
            potionCounter.Initialize(_catalog.GetPotion(potionType));
            _potionCounters.Add(potionCounter);
            _equipmentArea.AddChild(potionCounter);
        }
    }

    private void CreateWeaponSetTabs()
    {
        foreach (var position in WeaponSetTabPositions)
        {
            var weaponSetTabs = new WeaponSetTabs { Position = position };
            weaponSetTabs.Initialize(_character, _catalog);
            _weaponSetTabs.Add(weaponSetTabs);
            _equipmentArea.AddChild(weaponSetTabs);
        }
    }

    private void CreateGemSummary()
    {
        _gemSummaryButton.Icon = GD.Load<Texture2D>(GemSummaryIconPath);
        _gemSummaryButton.ExpandIcon = true;
        _gemSummaryButton.Flat = true;
        _gemSummaryButton.FocusMode = FocusModeEnum.None;
        _gemSummaryButton.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        _gemSummaryButton.CustomMinimumSize = new Vector2(54f, 30f);
        _gemSummaryButton.AddThemeConstantOverride("icon_max_width", 22);
        _gemSummaryButton.AddThemeFontSizeOverride("font_size", 14);
        _gemSummaryButton.Pressed += SendGems;
        _essenceRow.AddChild(_gemSummaryButton);
    }

    private void SendGems()
    {
        if (_itemReceivers.OfType<IGemReceiver>().FirstOrDefault(receiver => receiver.IsReceiving) is not { } gemReceiver)
        {
            return;
        }

        gemReceiver.ReceiveAllGems();
    }

    private void RefreshGemSummary()
    {
        var gemLines = _catalog.Gems
            .Where(gem => _character.Gems.Count(gem.Id) > 0)
            .Select(gem => $"{gem.Name} ×{_character.Gems.Count(gem.Id)}")
            .ToList();
        var gemReceiver = _itemReceivers.OfType<IGemReceiver>().FirstOrDefault(receiver => receiver.IsReceiving);
        var summary = gemLines.Count == 0 ? "Gemas: nenhuma" : $"Gemas\n{string.Join("\n", gemLines)}";
        _gemSummaryButton.Text = $"×{_character.Gems.Counts.Values.Sum():N0}";
        _gemSummaryButton.TooltipText = gemReceiver is null
            ? $"{summary}\n\nEngaste na bancada (aba Gemas)."
            : $"{summary}\n\n{gemReceiver.GemHint}";
    }

    private void MoveGoldToCurrencyRow()
    {
        _goldLabel.Reparent(_essenceRow, false);
        _essenceRow.MoveChild(_goldLabel, 1);
        _goldLabel.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _goldLabel.CustomMinimumSize = new Vector2(96f, 0f);
    }

    private void CreateTransitionEffects()
    {
        _flightLayer = new ItemFlightLayer();
        AddChild(_flightLayer);
        _transitionAnimator = new EquipmentTransitionAnimator(
            _flightLayer,
            _equipmentButtons,
            _inventoryButtons,
            _inventoryGrid.GetParent<Control>(),
            _catalog);
        _attackReadout = StatReadout.ReplacePlaceholder(_attackLabel);
        _defenseReadout = StatReadout.ReplacePlaceholder(_defenseLabel);
    }

    private void Activate(ItemSlotButton sourceButton, ItemInstance item)
    {
        if (ActiveReceiver is not { } receiver)
        {
            Equip(sourceButton, item);
            return;
        }

        if (IsRefusedByLock(sourceButton, item, receiver))
        {
            return;
        }

        receiver.Receive(item);
    }

    private void QuickMove(ItemSlotButton sourceButton, ItemInstance item)
    {
        if (ActiveReceiver is not { } receiver)
        {
            Equip(sourceButton, item);
            return;
        }

        if (IsRefusedByLock(sourceButton, item, receiver))
        {
            return;
        }

        receiver.QuickReceive(item);
    }

    private bool IsRefusedByLock(ItemSlotButton sourceButton, ItemInstance item, IItemReceiver receiver)
    {
        if (!receiver.RefusesLockedItems || !_character.IsLocked(item))
        {
            return false;
        }

        sourceButton.Shake();
        ShowHint(LockedHint, WarningColor);
        return true;
    }

    private void Equip(ItemSlotButton sourceButton, ItemInstance item)
    {
        if (ActiveReceiver?.Reserves(item) == true)
        {
            sourceButton.Shake();
            return;
        }

        var equippedItem = new ItemDeparture(item, sourceButton.GetGlobalIconRect());
        var replacedItems = DescribeReplacedItems(item);
        if (_character.TryEquip(item))
        {
            _transitionAnimator.AnimateEquip(equippedItem, replacedItems);
            return;
        }

        sourceButton.Shake();
        ShowHint(_character.CanUse(item) ? FullInventoryHint : OtherClassHint, WarningColor);
    }

    private List<ItemDeparture> DescribeReplacedItems(ItemInstance item)
    {
        var replacedItems = _character.FindReplacedItems(item);
        return _character.Equipment
            .Where(equipped => replacedItems.Contains(equipped.Value))
            .Select(equipped => new ItemDeparture(equipped.Value, _equipmentButtons[equipped.Key].GetGlobalIconRect()))
            .ToList();
    }

    private void Unequip(EquipmentSlot slot, ItemInstance item)
    {
        var slotButton = _equipmentButtons[slot];
        var unequippedItem = new ItemDeparture(item, slotButton.GetGlobalIconRect());
        _character.Unequip(slot);
        if (_character.Equipment.GetValueOrDefault(slot) != item)
        {
            _transitionAnimator.AnimateReturnToInventory(unequippedItem);
            return;
        }

        slotButton.Shake();
        ShowHint(NoRoomToUnequipHint, WarningColor);
    }

    private void DropOnGround(ItemSlotButton sourceButton, ItemInstance item)
    {
        if (ActiveReceiver is not null)
        {
            return;
        }

        if (_character.IsLocked(item))
        {
            sourceButton.Shake();
            ShowHint(LockedHint, WarningColor);
            return;
        }

        _character.RequestDrop(item);
    }

    private void SendEssence(EssenceDefinition essence, bool isMovingAll)
    {
        if (ActiveReceiver is not IEssenceReceiver essenceReceiver)
        {
            return;
        }

        essenceReceiver.ReceiveEssence(essence, isMovingAll);
    }

    private void HandleVisibilityChanged()
    {
        if (Visible)
        {
            RefreshWhenVisible();
            return;
        }

        _flightLayer.LandAll();
        _attackReadout.ForgetShownValues();
        _defenseReadout.ForgetShownValues();
    }

    private void AddPotionBeltRow(Character character, GameCatalog catalog)
    {
        _potionBeltRow.Initialize(character.PotionBelt, catalog);
        var essenceRowParent = _essenceRow.GetParent();
        essenceRowParent.AddChild(_potionBeltRow);
        essenceRowParent.MoveChild(_potionBeltRow, _essenceRow.GetIndex() + 1);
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
            _inventoryButtons[buttonIndex].DisplaySearchState(DescribeSearchState(item));
            _inventoryButtons[buttonIndex].DisplayLock(item is not null && _character.IsLocked(item));
        }

        RefreshCapacity();
        _goldLabel.Text = $"Ouro  {_wallet.Gold:N0}";
        _essenceRow.Display(_character.Essences.Count, (receiver as IEssenceReceiver)?.EssenceHint ?? string.Empty);
        RefreshGemSummary();
        _potionBeltRow.Display();
        ShowHint(DescribeShortcuts(receiver), HintColor);
        RefreshStats();
        _potionCounters.ForEach(potionCounter => potionCounter.Display(_character));
        _weaponSetTabs.ForEach(weaponSetTabs => weaponSetTabs.Refresh());
    }

    private ItemSearchState DescribeSearchState(ItemInstance? item)
    {
        if (!_searchQuery.IsActive)
        {
            return ItemSearchState.Neutral;
        }

        return item is not null && _itemSearch.Matches(item, _searchQuery.Text)
            ? ItemSearchState.Match
            : ItemSearchState.Miss;
    }

    private void RefreshCapacity()
    {
        var usedSlots = _character.Inventory.Count;
        var isAlmostFull = usedSlots >= Character.InventoryCapacity * AlmostFullRatio;
        _capacityLabel.Text = isAlmostFull
            ? $"Mochila  {usedSlots}/{Character.InventoryCapacity}  (quase cheia)"
            : $"Mochila  {usedSlots}/{Character.InventoryCapacity}";
        _capacityLabel.AddThemeColorOverride("font_color", isAlmostFull ? WarningColor : CapacityColor);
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
        var attackEstimate = _damageEstimator.EstimateAttack();
        _attackReadout.Display(
        [
            new StatReading("DPS", attackEstimate.DamagePerSecond, $"{attackEstimate.DamagePerSecond:N0}"),
            new StatReading(SpeedTexts.DescribeShortRate(stats.SpeedStat), stats.AttacksPerSecond, $"{stats.AttacksPerSecond:0.0}"),
            new StatReading("Crítico", stats.CriticalChance, $"{stats.CriticalChance * 100f:0.#}%")
        ]);
        _defenseReadout.Display(
        [
            new StatReading("Vida", stats.MaximumHealth, $"{stats.MaximumHealth:0}"),
            new StatReading("Armadura", stats.Armor, $"{stats.Armor:0}"),
            new StatReading("Bloqueio", stats.BlockChance, $"{stats.BlockChance * 100f:0.#}%")
        ]);
    }

    private static string DescribeShortcuts(IItemReceiver? receiver)
    {
        var actionHint = receiver is null ? EquipHint : $"{receiver.InventoryHint}   •   {ReceiverEquipHint}";
        return $"{actionHint}\n{ShortcutsHint}";
    }

    private void ShowHint(string hint, Color color)
    {
        _hintLabel.Text = hint;
        _hintLabel.Modulate = color;
    }

    private sealed record EquipmentSlotLayout(EquipmentSlot Slot, Rect2 Area, string GhostIcon);
}
