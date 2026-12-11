using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class StashPanel : PanelContainer, IItemReceiver, IEssenceReceiver
{
    private const int ColumnCount = 8;
    private const int ItemsTabIndex = 0;
    private const int CurrencyTabIndex = 1;
    private const string FailureStatus = "Não foi possível salvar o baú. O item ficou onde estava.";

    private static readonly Vector2 SlotSize = new(48f, 48f);
    private static readonly string[] TabTitles = ["Itens", "Moedas"];

    private readonly List<ItemSlotButton> _slotButtons = [];
    private readonly Label _statusLabel = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly VBoxContainer _itemsView = new();
    private readonly CurrencyStashView _currencyView = new();
    private readonly PanelTabs _tabs = new();

    private Character _character = null!;
    private GameCatalog _catalog = null!;
    private AccountStash _stash = null!;
    private AccountCurrencyStash _currencyStash = null!;

    public event Action? ReservationsChanged;

    public bool IsReceiving => Visible;

    public string InventoryHint => _currencyView.Visible
        ? "Clique nas essências: guardar 1   •   Shift: guardar todas"
        : "Clique: guardar no baú";

    public string EssenceHint => "Clique: guardar 1 no baú\nShift + clique: guardar todas";

    public void Initialize(
        Character character,
        GameCatalog catalog,
        AccountStash stash,
        AccountCurrencyStash currencyStash,
        ItemTooltip tooltip)
    {
        _character = character;
        _catalog = catalog;
        _stash = stash;
        _currencyStash = currencyStash;
        BuildContent(tooltip);
        stash.Changed += Refresh;
        VisibilityChanged += HandleVisibility;
    }

    public bool Reserves(ItemInstance item) => false;

    public void Receive(ItemInstance item)
    {
        ShowResult(_stash.Deposit(item, _character), "O baú está cheio.");
    }

    public void ReceiveEssence(EssenceDefinition essence, bool isMovingAll)
    {
        ShowTab(CurrencyTabIndex);
        _currencyView.Deposit(essence, isMovingAll);
    }

    private void BuildContent(ItemTooltip tooltip)
    {
        var header = new PanelHeader();
        header.Initialize("Baú compartilhado", () => Visible = false);
        _tabs.Initialize(TabTitles, ItemsTabIndex);
        _tabs.TabSelected += ShowTab;
        BuildItemsView(tooltip);
        _currencyView.Initialize(_character, _catalog, _currencyStash);
        _currencyView.Visible = false;

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 8);
        content.AddChild(header);
        content.AddChild(_tabs);
        content.AddChild(_itemsView);
        content.AddChild(_currencyView);
        AddChild(content);
    }

    private void BuildItemsView(ItemTooltip tooltip)
    {
        var sortButton = new Button { Text = "Organizar", FocusMode = FocusModeEnum.None };
        sortButton.Pressed += _stash.Sort;
        _statusLabel.AddThemeFontSizeOverride("font_size", 13);
        _itemsView.SizeFlagsVertical = SizeFlags.ExpandFill;
        _itemsView.AddThemeConstantOverride("separation", 8);
        _itemsView.AddChild(CreateSlots(tooltip));
        _itemsView.AddChild(_statusLabel);
        _itemsView.AddChild(sortButton);
    }

    private ScrollContainer CreateSlots(ItemTooltip tooltip)
    {
        var grid = new GridContainer { Columns = ColumnCount };
        for (var slotIndex = 0; slotIndex < AccountStash.Capacity; slotIndex++)
        {
            var slotButton = new ItemSlotButton();
            slotButton.Initialize(SlotSize);
            slotButton.PrimaryClicked += Withdraw;
            slotButton.Hovered += tooltip.Track;
            _slotButtons.Add(slotButton);
            grid.AddChild(slotButton);
        }

        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        scroll.AddChild(grid);
        return scroll;
    }

    private void ShowTab(int tabIndex)
    {
        _tabs.Select(tabIndex);
        _itemsView.Visible = tabIndex == ItemsTabIndex;
        _currencyView.Visible = tabIndex == CurrencyTabIndex;
        _currencyView.ClearStatus();
        ReservationsChanged?.Invoke();
    }

    private void HandleVisibility()
    {
        if (Visible)
        {
            ShowTab(ItemsTabIndex);
            _stash.Reload();
            _currencyStash.Reload(_character);
        }

        ReservationsChanged?.Invoke();
    }

    private void Withdraw(ItemInstance item)
    {
        ShowResult(_stash.Withdraw(item, _character), "Sua mochila está cheia.");
    }

    private void ShowResult(StashTransferResult result, string fullStatus)
    {
        if (result == StashTransferResult.Completed)
        {
            return;
        }

        _statusLabel.Text = result == StashTransferResult.DestinationFull ? fullStatus : FailureStatus;
    }

    private void Refresh()
    {
        for (var slotIndex = 0; slotIndex < _slotButtons.Count; slotIndex++)
        {
            _slotButtons[slotIndex].Display(_stash.Items.ElementAtOrDefault(slotIndex), _catalog);
        }

        _statusLabel.Text = $"Só você vê. Vale para todos os seus personagens.   {_stash.Items.Count}/{AccountStash.Capacity}";
    }
}
