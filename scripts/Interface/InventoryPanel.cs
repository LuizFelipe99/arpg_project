using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Mobile;
using ArpgBase.Persistence;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Interface;

public partial class InventoryPanel : PanelContainer
{
    private static string EquipHint => MobilePlatform.IsActive
        ? Localize("Toque: ver   •   Toque de novo: equipar ou usar")
        : Localize("Clique ou botão direito: equipar ou usar");
    private static string ReceiverEquipHint => MobilePlatform.IsActive
        ? Localize("Segure: mais opções")
        : Localize("Botão direito: equipar ou usar");
    private static string ShortcutsHint => MobilePlatform.IsActive
        ? Localize("Segure: travar, jogar no chão ou mostrar no chat")
        : Localize("Ctrl + botão direito: jogar no chão   •   Shift + botão direito: travar\nShift + clique: mostrar no chat   •   Alt: faixas");
    private static string LockedHint => Localize("Item travado. Shift + botão direito destrava.");
    private static string OtherClassHint => Localize("Item de outra classe. Guarde no baú ou troque com um amigo.");
    private static string FullInventoryHint => Localize("Libere espaço no inventário para trocar este item.");
    private const float AlmostFullRatio = 0.9f;
    private static string NoRoomToUnequipHint => Localize("Libere espaço no inventário para remover este item.");
    private static string CurrencyIdleHint => Localize("Botão direito: pegar e usar na hora num item da mochila.");
    private static string MissingCurrencyHint => Localize("Você não tem nenhuma deste tipo.");
    private const int ItemTabIndex = 0;
    private const int CurrencyTabIndex = 1;
    private const int BagTabFontSize = 13;
    private const float CurrencyCellSize = 44f;
    private const float GemCellSize = 34f;
    private const int CurrencyCellSpacing = 3;
    private static string EquippedItemRefusal => Localize("Tire o item para usar nele: só funciona em itens da mochila.");

    private static readonly Vector2 InventorySlotSize = new(48f, 48f);
    private static readonly Color HintColor = new(1f, 1f, 1f, 0.6f);
    private static readonly Color WarningColor = new(1f, 0.48f, 0.42f);
    private static readonly Color SuccessColor = new(0.5f, 0.88f, 0.54f);

    private static readonly Vector2[] WeaponSetTabPositions = [new(24f, 36f), new(312f, 36f)];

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
    private readonly PanelTabs _bagTabs = new();
    private readonly CurrencyBoard _currencyBoard = new();
    private readonly ScrollContainer _currencyScroll = CreateCurrencyScroll();
    private readonly List<WeaponSetTabs> _weaponSetTabs = [];
    private readonly PotionSlotBar _potionSlotBar = new();

    [Export] private Control _equipmentArea = null!;
    [Export] private GridContainer _inventoryGrid = null!;
    [Export] private Label _goldLabel = null!;
    [Export] private Label _attackLabel = null!;
    [Export] private Label _defenseLabel = null!;
    [Export] private Label _hintLabel = null!;
    [Export] private Button _sortButton = null!;
    [Export] private Button _closeButton = null!;

    public event Action<ItemInstance>? ItemLinkRequested;

    private int _openTabIndex = ItemTabIndex;
    private string _idleHint = string.Empty;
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
    private CurrencyApplier _currencyApplier = null!;
    private IActionRunner _actions = null!;
    private readonly HeldCurrency _heldCurrency = new();
    private readonly AffixChoiceMenu _affixChoiceMenu = new();

    private IItemReceiver? ActiveReceiver => _itemReceivers.FirstOrDefault(receiver => receiver.IsReceiving);

    private ICurrencyReceiver? ActiveCurrencyReceiver =>
        _itemReceivers.OfType<ICurrencyReceiver>().FirstOrDefault(receiver => receiver.IsReceiving);

    public void Initialize(
        Character character,
        GameCatalog catalog,
        AccountWallet wallet,
        IReadOnlyList<IItemReceiver> itemReceivers,
        ItemSearchQuery searchQuery,
        ItemTooltip tooltip,
        CurrencyApplier currencyApplier,
        IActionRunner actions)
    {
        _actions = actions;
        _currencyApplier = currencyApplier;
        AddChild(_affixChoiceMenu);
        _searchQuery = searchQuery;
        _itemSearch = new ItemSearch(catalog);
        _hintLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _character = character;
        _catalog = catalog;
        _wallet = wallet;
        _itemReceivers = itemReceivers;
        CreateSilhouette();
        CreateEquipmentButtons(tooltip);
        CreateCurrencyPage();
        CreateInventoryButtons(tooltip);
        CreateTransitionEffects();
        CreateWeaponSetTabs();
        _damageEstimator = new DamageEstimator(catalog, character);
        _goldLabel.HorizontalAlignment = HorizontalAlignment.Right;
        AddPotionSlotBar(character, catalog);
        _sortButton.Pressed += character.SortInventory;
        _closeButton.Pressed += () => Visible = false;
        var frameRefresh = new FrameRefresh(this, RefreshWhenVisible);
        character.Changed += frameRefresh.Request;
        wallet.Changed += frameRefresh.Request;
        searchQuery.Changed += RefreshWhenVisible;
        VisibilityChanged += HandleVisibilityChanged;
        _heldCurrency.Changed += RefreshWhenVisible;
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
            slotButton.PrimaryClicked += item => HandleEquipmentClick(layout.Slot, item);
            slotButton.LinkClicked += item => ItemLinkRequested?.Invoke(item);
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
            inventoryButton.PrimaryClicked += item => HandleInventoryClick(inventoryButton, item, Activate);
            inventoryButton.QuickMoveClicked += item => HandleInventoryClick(inventoryButton, item, QuickMove);
            inventoryButton.LinkClicked += item => ItemLinkRequested?.Invoke(item);
            inventoryButton.LockToggleClicked += _character.ToggleLock;
            inventoryButton.SecondaryClicked += item => HandleInventorySecondaryClick(inventoryButton, item);
            inventoryButton.Hovered += ShowHeldCurrencyVerdict;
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

    private static ScrollContainer CreateCurrencyScroll()
    {
        return new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
    }

    private void CreateCurrencyPage()
    {
        _currencyBoard.Initialize(_catalog, CurrencyCellSize, GemCellSize, CurrencyCellSpacing);
        _currencyBoard.SizeFlagsHorizontal = SizeFlags.Expand | SizeFlags.ShrinkCenter;
        _currencyBoard.PrimaryClicked += SendCurrency;
        _currencyBoard.SecondaryClicked += HandleCurrencySecondaryClick;
        _currencyScroll.AddChild(_currencyBoard);
        var itemScroll = _inventoryGrid.GetParent();
        itemScroll.AddSibling(_currencyScroll);
        _bagTabs.Initialize([string.Empty, string.Empty], ItemTabIndex, BagTabFontSize);
        _bagTabs.TabSelected += OpenTab;
        var bagRow = _sortButton.GetParent();
        bagRow.AddChild(_bagTabs);
        bagRow.MoveChild(_bagTabs, 0);
        OpenTab(ItemTabIndex);
    }

    private void OpenTab(int tabIndex)
    {
        _openTabIndex = tabIndex;
        _bagTabs.Select(tabIndex);
        _inventoryGrid.GetParent<Control>().Visible = tabIndex == ItemTabIndex;
        _currencyScroll.Visible = tabIndex == CurrencyTabIndex;
        _sortButton.Disabled = tabIndex != ItemTabIndex;
        if (!_heldCurrency.IsHolding)
        {
            ShowIdleHint(DescribeOpenTab());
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

    public override void _Input(InputEvent inputEvent)
    {
        if (!_heldCurrency.IsHolding || !IsCancelingHeldCurrency(inputEvent))
        {
            return;
        }

        _heldCurrency.Release();
        GetViewport().SetInputAsHandled();
    }

    private bool IsCancelingHeldCurrency(InputEvent inputEvent)
    {
        if (inputEvent is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            return true;
        }

        return inputEvent is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }
            && GetViewport().GuiGetHoveredControl() is null;
    }

    private void HandleCurrencySecondaryClick(CurrencySlotButton currencyButton)
    {
        if (ActiveCurrencyReceiver is not null)
        {
            SendCurrency(currencyButton.Currency, false);
            return;
        }

        if (_heldCurrency.Currency == currencyButton.Currency)
        {
            _heldCurrency.Release();
            return;
        }

        if (CountCarried(currencyButton.Currency.Id) == 0)
        {
            ShowHint(MissingCurrencyHint, WarningColor);
            return;
        }

        _heldCurrency.Hold(currencyButton);
        OpenTab(ItemTabIndex);
    }

    private void HandleInventoryClick(
        ItemSlotButton sourceButton,
        ItemInstance item,
        Action<ItemSlotButton, ItemInstance> handleWithoutCurrency)
    {
        if (_heldCurrency.Currency is not { } currency)
        {
            handleWithoutCurrency(sourceButton, item);
            return;
        }

        UseHeldCurrency(sourceButton, item, currency);
    }

    private void HandleInventorySecondaryClick(ItemSlotButton sourceButton, ItemInstance item)
    {
        if (_heldCurrency.IsHolding)
        {
            _heldCurrency.Release();
            return;
        }

        Equip(sourceButton, item);
    }

    private void HandleEquipmentClick(EquipmentSlot slot, ItemInstance item)
    {
        if (!_heldCurrency.IsHolding)
        {
            Unequip(slot, item);
            return;
        }

        _equipmentButtons[slot].Shake();
        ShowHint(EquippedItemRefusal, WarningColor);
    }

    private void UseHeldCurrency(ItemSlotButton sourceButton, ItemInstance item, CurrencyDisplay currency)
    {
        if (_actions.IsBusy)
        {
            return;
        }

        if (FindHeldCurrencyRejection(currency, item) is { } rejection)
        {
            sourceButton.Shake();
            ShowHint(rejection, WarningColor);
            return;
        }

        var isKeepingCurrency = Input.IsKeyPressed(Key.Shift);
        var choosableAffixes = _currencyApplier.ListChoosableAffixes(item, currency.Id);
        if (choosableAffixes.Count == 0)
        {
            ApplyHeldCurrency(sourceButton, item, currency, null, isKeepingCurrency);
            return;
        }

        ShowHint(Localize($"Escolha o bônus para {currency.Name}."), HintColor);
        _affixChoiceMenu.Offer(
            sourceButton,
            choosableAffixes,
            chosenStat => ApplyHeldCurrency(sourceButton, item, currency, chosenStat, isKeepingCurrency));
    }

    private async void ApplyHeldCurrency(
        ItemSlotButton sourceButton,
        ItemInstance item,
        CurrencyDisplay currency,
        StatType? chosenStat,
        bool isKeepingCurrency)
    {
        var goldCost = _currencyApplier.CalculateCost(item, currency.Id);
        var result = await _actions.RunAsync(new UseCurrency(item.Id, currency.Id, chosenStat));
        if (result.Item is not { } modifiedItem)
        {
            sourceButton.Shake();
            ShowHint(result.FailureReason, WarningColor);
            return;
        }

        if (!isKeepingCurrency || CountCarried(currency.Id) == 0)
        {
            _heldCurrency.Release();
        }

        sourceButton.Glow(Color.FromHtml(_catalog.GetRarity(modifiedItem.RarityId).ColorHex));
        ShowHint(DescribeCurrencyUse(currency, modifiedItem, goldCost), SuccessColor);
    }

    private string DescribeCurrencyUse(CurrencyDisplay currency, ItemInstance modifiedItem, long goldCost)
    {
        var costText = goldCost > 0L ? Localize($" (-{goldCost:N0} ouro)") : string.Empty;
        return Localize($"{currency.Name} em {_catalog.GetItem(modifiedItem.DefinitionId).Name}: pronto{costText}.");
    }

    private void ShowHeldCurrencyVerdict(ItemSlotButton hoveredButton)
    {
        if (_heldCurrency.Currency is not { } currency)
        {
            return;
        }

        if (hoveredButton.Item is not { } item)
        {
            ShowHint(DescribeHeldCurrency(currency), HintColor);
            return;
        }

        if (FindHeldCurrencyRejection(currency, item) is { } rejection)
        {
            ShowHint(rejection, WarningColor);
            return;
        }

        var goldCost = _currencyApplier.CalculateCost(item, currency.Id);
        var costText = goldCost > 0L ? Localize($" Custa {goldCost:N0} ouro.") : string.Empty;
        ShowHint(
            Localize($"Clique para usar {currency.Name} em {_catalog.GetItem(item.DefinitionId).Name}.{costText}\nNão dá para desfazer."),
            HintColor);
    }

    private string? FindHeldCurrencyRejection(CurrencyDisplay currency, ItemInstance item)
    {
        return _character.IsLocked(item) ? LockedHint : _currencyApplier.FindRejection(item, currency.Id);
    }

    private static string DescribeHeldCurrency(CurrencyDisplay currency)
    {
        return Localize($"Na mão: {currency.Name}. Clique num item da mochila para usar.\nShift + clique: usar e continuar na mão   •   Botão direito ou Esc: soltar.");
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

        if (item.IsUnidentified)
        {
            Identify(sourceButton, item);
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

    private async void Identify(ItemSlotButton sourceButton, ItemInstance item)
    {
        if (_actions.IsBusy)
        {
            return;
        }

        var result = await _actions.RunAsync(new IdentifyItem(item.Id));
        if (result.Item is not { } identifiedItem)
        {
            sourceButton.Shake();
            ShowHint(result.FailureReason, WarningColor);
            return;
        }

        sourceButton.Glow(Color.FromHtml(_catalog.GetRarity(identifiedItem.RarityId).ColorHex));
        ShowHint(Localize($"{_catalog.GetItem(identifiedItem.DefinitionId).Name}: identificado!"), SuccessColor);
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
        OpenTab(ItemTabIndex);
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

    private void SendCurrency(CurrencyDisplay currency, bool isMovingAll)
    {
        if (ActiveCurrencyReceiver is not { } currencyReceiver)
        {
            ShowHint(CurrencyIdleHint, HintColor);
            return;
        }

        currencyReceiver.ReceiveCurrency(currency.Id, isMovingAll);
    }

    private void HandleVisibilityChanged()
    {
        if (Visible)
        {
            RefreshWhenVisible();
            return;
        }

        _idleHint = string.Empty;
        _affixChoiceMenu.Hide();
        _heldCurrency.Release();
        _flightLayer.LandAll();
        _attackReadout.ForgetShownValues();
        _defenseReadout.ForgetShownValues();
    }

    private void AddPotionSlotBar(Character character, GameCatalog catalog)
    {
        _potionSlotBar.Initialize(character, catalog);
        var equipmentParent = _equipmentArea.GetParent();
        equipmentParent.AddChild(_potionSlotBar);
        equipmentParent.MoveChild(_potionSlotBar, _equipmentArea.GetIndex() + 1);
    }

    private void RefreshWhenVisible()
    {
        if (!Visible)
        {
            return;
        }

        var receiver = ActiveReceiver;
        if (receiver is not null && _heldCurrency.IsHolding)
        {
            _heldCurrency.Release();
            return;
        }

        RefreshEquipment();
        for (var buttonIndex = 0; buttonIndex < _inventoryButtons.Count; buttonIndex++)
        {
            var item = _character.Inventory.ElementAtOrDefault(buttonIndex);
            var isReserved = item is not null && receiver?.Reserves(item) == true;
            _inventoryButtons[buttonIndex].Display(item, _catalog, isReserved);
            _inventoryButtons[buttonIndex].DisplaySearchState(DescribeSearchState(item));
            _inventoryButtons[buttonIndex].DisplayLock(item is not null && _character.IsLocked(item));
        }

        RefreshCurrencies();
        RefreshTabTitles();
        _goldLabel.Text = Localize($"Ouro {_wallet.Gold:N0}");
        _potionSlotBar.Display();
        var hint = _heldCurrency.Currency is { } heldCurrency
            ? DescribeHeldCurrency(heldCurrency)
            : DescribeOpenTab();
        ShowIdleHint(hint);
        RefreshStats();
        _weaponSetTabs.ForEach(weaponSetTabs => weaponSetTabs.Refresh());
    }

    private ItemSearchState DescribeSearchState(ItemInstance? item)
    {
        if (_heldCurrency.Currency is { } heldCurrency)
        {
            return item is not null && FindHeldCurrencyRejection(heldCurrency, item) is null
                ? ItemSearchState.Match
                : ItemSearchState.Miss;
        }

        if (!_searchQuery.IsActive)
        {
            return ItemSearchState.Neutral;
        }

        return item is not null && _itemSearch.Matches(item, _searchQuery.Text)
            ? ItemSearchState.Match
            : ItemSearchState.Miss;
    }

    private void RefreshCurrencies()
    {
        _currencyBoard.Display(CountCarried, ActiveCurrencyReceiver?.CurrencyHint ?? CurrencyIdleHint);
    }

    private int CountCarried(string currencyId)
    {
        return _character.FindCurrencyPouch(currencyId).Count(currencyId);
    }

    private void RefreshTabTitles()
    {
        var itemCount = _character.Inventory.Count;
        var isAlmostFull = itemCount >= Character.InventoryCapacity * AlmostFullRatio;
        _bagTabs.Rename(ItemTabIndex, Localize($"Mochila {itemCount}/{Character.InventoryCapacity}"));
        _bagTabs.Paint(ItemTabIndex, isAlmostFull ? WarningColor : Colors.White);
        _bagTabs.Rename(CurrencyTabIndex, Localize($"Cristais {_character.CarriedCurrencyCount:N0}"));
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
            new StatReading(Localize("Crítico"), stats.CriticalChance, $"{stats.CriticalChance * 100f:0.#}%")
        ]);
        _defenseReadout.Display(
        [
            new StatReading(Localize("Vida"), stats.MaximumHealth, $"{stats.MaximumHealth:0}"),
            new StatReading(Localize("Armadura"), stats.Armor, $"{stats.Armor:0}"),
            new StatReading(Localize("Bloqueio"), stats.BlockChance, $"{stats.BlockChance * 100f:0.#}%")
        ]);
    }

    private string DescribeOpenTab()
    {
        return _openTabIndex == CurrencyTabIndex
            ? ActiveCurrencyReceiver?.CurrencyHint ?? CurrencyIdleHint
            : DescribeShortcuts(ActiveReceiver);
    }

    private static string DescribeShortcuts(IItemReceiver? receiver)
    {
        var actionHint = receiver is null ? EquipHint : $"{receiver.InventoryHint}   •   {ReceiverEquipHint}";
        return $"{actionHint}\n{ShortcutsHint}";
    }

    private void ShowIdleHint(string hint)
    {
        if (hint == _idleHint)
        {
            return;
        }

        _idleHint = hint;
        ShowHint(hint, HintColor);
    }

    private void ShowHint(string hint, Color color)
    {
        _hintLabel.Text = hint;
        _hintLabel.Modulate = color;
    }

    private sealed record EquipmentSlotLayout(EquipmentSlot Slot, Rect2 Area, string GhostIcon);
}
