using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class StashPanel : PanelContainer, IItemReceiver, ICurrencyReceiver
{
    private static string FailureStatus => Localize("Não foi possível salvar o baú. O item ficou onde estava.");
    private static string PrivacyText => Localize("Só você vê. Vale para todos os seus personagens.");
    private static string ItemsUsageText =>
        Localize("Clique: tirar   •   Arraste para mover ou para outra aba   •   Botão direito na aba: nome, cor e o que recebe");

    private static string[] SortOrderNames => [Localize("Raridade"), Localize("Tipo"), Localize("Nível"), Localize("Classe")];

    private static readonly Vector2 SlotSize = new(46f, 46f);

    private readonly List<StashSlotButton> _slotButtons = [];
    private readonly Label _statusLabel = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Label _countLabel = new() { HorizontalAlignment = HorizontalAlignment.Right };
    private readonly OptionButton _sortOrderOption = new() { FocusMode = FocusModeEnum.None };
    private readonly VBoxContainer _itemsView = new();
    private readonly CurrencyStashView _currencyView = new();
    private readonly StashTabBar _tabBar = new();
    private readonly StashTabEditor _tabEditor = new();
    private readonly LineEdit _searchEdit = new()
    {
        PlaceholderText = Localize("Buscar: nome, raridade, tipo ou atributo (Ctrl + F)"),
        ClearButtonEnabled = true,
        SizeFlagsHorizontal = SizeFlags.ExpandFill
    };

    private Character _character = null!;
    private IActionRunner _actions = null!;
    private GameCatalog _catalog = null!;
    private AccountStash _stash = null!;
    private AccountCurrencyStash _currencyStash = null!;
    private AccountWallet _wallet = null!;
    private ItemSearchQuery _searchQuery = null!;
    private ItemSearch _itemSearch = null!;
    private int _activeTabIndex;
    private int _lastItemTabIndex;

    public event Action? ReservationsChanged;

    public bool IsReceiving => Visible;

    public string InventoryHint => _currencyView.Visible
        ? Localize("Cristais: guarde pela aba ao lado")
        : Localize("Clique: guardar na aba aberta   •   Ctrl + clique: na aba que recebe o tipo");

    public string CurrencyHint => Localize("Clique: guardar 1 no baú   •   Shift + clique: guardar todas");

    public void Initialize(StashServices services, ItemTooltip tooltip)
    {
        _character = services.Character;
        _actions = services.Actions;
        _catalog = services.Catalog;
        _stash = services.Stash;
        _currencyStash = services.CurrencyStash;
        _wallet = services.Wallet;
        _searchQuery = services.SearchQuery;
        _itemSearch = new ItemSearch(services.Catalog);
        BuildContent(tooltip);
        _stash.Changed += Refresh;
        _searchQuery.Changed += Refresh;
        VisibilityChanged += HandleVisibility;
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (!IsVisibleInTree() || inputEvent is not InputEventKey { Pressed: true, Keycode: Key.F, CtrlPressed: true })
        {
            return;
        }

        _searchEdit.GrabFocus();
        _searchEdit.SelectAll();
        GetViewport().SetInputAsHandled();
    }

    public bool Reserves(ItemInstance item) => false;

    public void Receive(ItemInstance item)
    {
        ShowResult(_stash.Deposit(item, _character, _lastItemTabIndex), Localize("Esta aba do baú está cheia."));
    }

    public void QuickReceive(ItemInstance item)
    {
        ShowResult(_stash.DepositByAffinity(item, _character, _lastItemTabIndex), Localize("A aba de destino está cheia."));
    }

    public void ReceiveCurrency(string currencyId, bool isMovingAll)
    {
        if (_actions.IsBusy)
        {
            return;
        }

        ShowTab(StashTabBar.CurrencyTabIndex);
        _currencyView.Deposit(currencyId, isMovingAll);
    }

    private void BuildContent(ItemTooltip tooltip)
    {
        var header = new PanelHeader();
        header.Initialize(Localize("Baú compartilhado"), () => Visible = false);
        _tabBar.Initialize(_stash);
        _tabBar.TabSelected += ShowTab;
        _tabBar.EditRequested += _tabEditor.Open;
        _tabBar.PayloadDropped += (payload, tabIndex) => MoveToTab(payload, tabIndex);
        _tabBar.BuyRequested += BuyTab;
        _tabEditor.Initialize(_stash, _catalog);
        _tabEditor.VisibilityChanged += () => _searchEdit.Visible = !_tabEditor.Visible;
        BuildItemsView(tooltip);
        _currencyView.Initialize(_character, _catalog, _currencyStash);
        _currencyView.Visible = false;

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 6);
        content.AddChild(header);
        content.AddChild(_tabBar);
        content.AddChild(_tabEditor);
        content.AddChild(CreateSearchRow());
        content.AddChild(_itemsView);
        content.AddChild(_currencyView);
        content.AddChild(CreateStatusRow());
        AddChild(content);
    }

    private LineEdit CreateSearchRow()
    {
        _searchEdit.AddThemeFontSizeOverride("font_size", 13);
        _searchEdit.TextChanged += _searchQuery.Change;
        _searchEdit.GuiInput += ClearSearchOnCancel;
        return _searchEdit;
    }

    private void ClearSearchOnCancel(InputEvent inputEvent)
    {
        if (!inputEvent.IsActionPressed("ui_cancel"))
        {
            return;
        }

        ClearSearch();
        _searchEdit.AcceptEvent();
    }

    private void ClearSearch()
    {
        _searchEdit.Text = string.Empty;
        _searchEdit.ReleaseFocus();
        _searchQuery.Change(string.Empty);
    }

    private void BuildItemsView(ItemTooltip tooltip)
    {
        _itemsView.AddThemeConstantOverride("separation", 6);
        _itemsView.AddChild(CreateSlots(tooltip));
        var usageLabel = new Label { Text = ItemsUsageText, Modulate = new Color(1f, 1f, 1f, 0.55f) };
        usageLabel.AddThemeFontSizeOverride("font_size", 11);
        _itemsView.AddChild(usageLabel);
        _itemsView.AddChild(CreateFooter());
    }

    private HBoxContainer CreateFooter()
    {
        var sortButton = new Button { Text = Localize("Organizar por"), FocusMode = FocusModeEnum.None };
        sortButton.Pressed += () => _stash.Sort(_activeTabIndex, (ItemSortOrder)_sortOrderOption.Selected);
        foreach (var sortOrderName in SortOrderNames)
        {
            _sortOrderOption.AddItem(sortOrderName);
        }

        var depositAllButton = new Button
        {
            Text = Localize("Guardar tudo"),
            FocusMode = FocusModeEnum.None,
            TooltipText = Localize("Guarda a mochila inteira, menos os itens travados, nas abas que recebem cada tipo")
        };
        depositAllButton.Pressed += DepositAll;
        var editButton = new Button { Text = Localize("Editar aba"), FocusMode = FocusModeEnum.None };
        editButton.Pressed += () => _tabEditor.Open(_activeTabIndex);
        _countLabel.AddThemeFontSizeOverride("font_size", 13);
        _countLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var footer = new HBoxContainer();
        footer.AddThemeConstantOverride("separation", 6);
        footer.AddChild(sortButton);
        footer.AddChild(_sortOrderOption);
        footer.AddChild(editButton);
        footer.AddChild(depositAllButton);
        footer.AddChild(_countLabel);
        return footer;
    }

    private HBoxContainer CreateStatusRow()
    {
        _statusLabel.AddThemeFontSizeOverride("font_size", 13);
        _statusLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _statusLabel.AddThemeColorOverride("font_color", new Color(1f, 0.75f, 0.55f));
        var privacyLabel = new Label { Text = PrivacyText, Modulate = new Color(1f, 1f, 1f, 0.5f) };
        privacyLabel.AddThemeFontSizeOverride("font_size", 11);
        var statusRow = new HBoxContainer();
        statusRow.AddChild(_statusLabel);
        statusRow.AddChild(privacyLabel);
        return statusRow;
    }

    private GridContainer CreateSlots(ItemTooltip tooltip)
    {
        var grid = new GridContainer { Columns = _stash.Rules.Columns };
        grid.AddThemeConstantOverride("h_separation", 2);
        grid.AddThemeConstantOverride("v_separation", 2);
        for (var slotPosition = 0; slotPosition < _stash.Rules.TabCapacity; slotPosition++)
        {
            var slotButton = new StashSlotButton();
            slotButton.InitializeSlot(SlotSize, slotPosition);
            slotButton.WithdrawRequested += (item, _) => Withdraw(item);
            slotButton.PayloadDropped += MoveToSlot;
            slotButton.Hovered += tooltip.Track;
            _slotButtons.Add(slotButton);
            grid.AddChild(slotButton);
        }

        return grid;
    }

    private void ShowTab(int tabIndex)
    {
        _activeTabIndex = tabIndex;
        _tabEditor.Close();
        if (tabIndex != StashTabBar.CurrencyTabIndex)
        {
            _lastItemTabIndex = tabIndex;
        }

        _itemsView.Visible = tabIndex != StashTabBar.CurrencyTabIndex;
        _currencyView.Visible = tabIndex == StashTabBar.CurrencyTabIndex;
        _currencyView.ClearStatus();
        _statusLabel.Text = string.Empty;
        _tabBar.Reveal(tabIndex);
        Refresh();
        ReservationsChanged?.Invoke();
    }

    private void HandleVisibility()
    {
        if (Visible)
        {
            _stash.Reload();
            _currencyStash.Reload(_character);
            ShowTab(Math.Clamp(_lastItemTabIndex, 0, _stash.Tabs.Count - 1));
        }
        else
        {
            _tabEditor.Close();
            ClearSearch();
        }

        ReservationsChanged?.Invoke();
    }

    private void DepositAll()
    {
        var summary = _stash.DepositAll(_character, _lastItemTabIndex);
        _statusLabel.Text = summary switch
        {
            { HasFailed: true } => FailureStatus,
            { DepositedCount: 0, SkippedCount: 0 } => Localize("Nada para guardar."),
            { SkippedCount: > 0 } => Localize($"{summary.DepositedCount} guardados, {summary.SkippedCount} não couberam."),
            _ => Localize($"{summary.DepositedCount} guardados.")
        };
    }

    private void Withdraw(ItemInstance item)
    {
        ShowResult(_stash.Withdraw(item, _character), Localize("Sua mochila está cheia."));
    }

    private void MoveToSlot(StashDragPayload payload, int slotPosition)
    {
        if (_activeTabIndex == StashTabBar.CurrencyTabIndex)
        {
            return;
        }

        _stash.TryMove(payload.Source, new StashLocation(_activeTabIndex, slotPosition));
    }

    private void MoveToTab(StashDragPayload payload, int tabIndex)
    {
        if (_stash.TryMoveToTab(payload.Source, tabIndex))
        {
            return;
        }

        _statusLabel.Text = payload.Source.TabIndex == tabIndex ? string.Empty : Localize("Essa aba está cheia.");
    }

    private async void BuyTab()
    {
        if (_actions.IsBusy)
        {
            return;
        }

        var price = _stash.NextTabPrice;
        if (_wallet.Gold < price)
        {
            _statusLabel.Text = Localize($"Faltam {price - _wallet.Gold:N0} de ouro para a aba nova.");
            return;
        }

        var outcome = await _actions.RunAsync(new BuyStashTab());
        if (!outcome.IsCompleted)
        {
            _statusLabel.Text = outcome.FailureReason;
            return;
        }

        ShowTab(_stash.Tabs.Count - 1);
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
        _tabBar.Display(_activeTabIndex, FindTabsWithMatches());
        if (_activeTabIndex == StashTabBar.CurrencyTabIndex || _activeTabIndex >= _stash.Tabs.Count)
        {
            return;
        }

        foreach (var slotButton in _slotButtons)
        {
            slotButton.TabIndex = _activeTabIndex;
            var item = _stash.FindItem(_activeTabIndex, slotButton.SlotPosition);
            slotButton.Display(item, _catalog);
            slotButton.DisplaySearchState(DescribeSearchState(item));
        }

        _countLabel.Text = $"{_stash.CountItems(_activeTabIndex)}/{_stash.Rules.TabCapacity}";
    }

    private HashSet<int> FindTabsWithMatches()
    {
        if (!_searchQuery.IsActive)
        {
            return [];
        }

        return Enumerable.Range(0, _stash.Tabs.Count)
            .Where(tabIndex => _stash.Tabs[tabIndex].Items.Values.Any(item => _itemSearch.Matches(item, _searchQuery.Text)))
            .ToHashSet();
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
}
