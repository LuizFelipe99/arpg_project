using ArpgBase.Accounts;
using ArpgBase.Actions;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class MarketBuyPage : VBoxContainer
{
    private const double SearchDelaySeconds = 0.4d;

    private static readonly EquipmentSlot[] Slots = Enum.GetValues<EquipmentSlot>();
    private static readonly (MarketOrder Order, string Name)[] Orders =
    [
        (MarketOrder.Newest, "Mais novos"),
        (MarketOrder.Cheapest, "Menor preço"),
        (MarketOrder.MostExpensive, "Maior preço"),
        (MarketOrder.HighestLevel, "Maior nível")
    ];

    private readonly LineEdit _searchEdit = new()
    {
        PlaceholderText = "Buscar: nome, tipo, classe ou atributo",
        ClearButtonEnabled = true,
        MaxLength = MarketRules.MaximumSearchLength
    };

    private readonly Godot.Timer _searchTimer = new() { OneShot = true, WaitTime = SearchDelaySeconds };
    private readonly OptionButton _slotOption = CreateOption();
    private readonly OptionButton _rarityOption = CreateOption();
    private readonly OptionButton _orderOption = CreateOption();
    private readonly List<MarketRow> _rows = [];
    private readonly Label _pageLabel = new()
    {
        HorizontalAlignment = HorizontalAlignment.Center,
        SizeFlagsHorizontal = SizeFlags.ExpandFill
    };

    private Button _previousButton = null!;
    private Button _nextButton = null!;
    private MarketServices _services = null!;
    private MarketPage _page = new([], false);
    private int _pageIndex;
    private int _requestNumber;
    private Guid? _confirmingId;

    public event Action<string, bool>? StatusChanged;

    public void Initialize(MarketServices services, ItemTooltip tooltip)
    {
        _services = services;
        AddThemeConstantOverride("separation", 6);
        AddChild(_searchTimer);
        AddChild(_searchEdit);
        AddChild(CreateFilterRow());
        AddChild(CreateRows(tooltip));
        AddChild(CreatePageRow());
        _searchTimer.Timeout += SearchFromStart;
        _searchEdit.TextChanged += _ => _searchTimer.Start();
        services.Wallet.Changed += RefreshWhenVisible;
    }

    public void SearchFromStart()
    {
        Open(0);
    }

    private static OptionButton CreateOption()
    {
        var option = new OptionButton
        {
            FocusMode = FocusModeEnum.None,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            ClipText = true
        };
        option.AddThemeFontSizeOverride("font_size", 13);
        return option;
    }

    private static Button CreateButton(string text, Action press)
    {
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", 13);
        button.Pressed += press;
        return button;
    }

    private HBoxContainer CreateFilterRow()
    {
        _slotOption.AddItem("Todos os tipos");
        foreach (var slot in Slots)
        {
            _slotOption.AddItem(SlotNames.DescribeSingular(slot));
        }

        _rarityOption.AddItem("Todas as raridades");
        foreach (var rarity in _services.Catalog.Rarities)
        {
            _rarityOption.AddItem(rarity.Name);
        }

        foreach (var (_, name) in Orders)
        {
            _orderOption.AddItem(name);
        }

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        foreach (var option in new[] { _slotOption, _rarityOption, _orderOption })
        {
            option.ItemSelected += _ => SearchFromStart();
            row.AddChild(option);
        }

        return row;
    }

    private VBoxContainer CreateRows(ItemTooltip tooltip)
    {
        var pageSize = _services.Catalog.Market.PageSize;
        var list = new VBoxContainer { CustomMinimumSize = new Vector2(0f, pageSize * 50f) };
        list.AddThemeConstantOverride("separation", 4);
        for (var rowIndex = 0; rowIndex < pageSize; rowIndex++)
        {
            var row = new MarketRow { Visible = false };
            row.Initialize(tooltip);
            _rows.Add(row);
            list.AddChild(row);
        }

        return list;
    }

    private HBoxContainer CreatePageRow()
    {
        _previousButton = CreateButton("Anterior", () => Open(_pageIndex - 1));
        _nextButton = CreateButton("Próxima", () => Open(_pageIndex + 1));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        row.AddChild(_previousButton);
        row.AddChild(_pageLabel);
        row.AddChild(CreateButton("Atualizar", () => Open(_pageIndex)));
        row.AddChild(_nextButton);
        return row;
    }

    private async void Open(int pageIndex)
    {
        var requestNumber = ++_requestNumber;
        _pageIndex = Math.Max(0, pageIndex);
        _confirmingId = null;
        var result = await _services.Market.SearchAsync(DescribeSearch());
        if (requestNumber != _requestNumber || !IsInstanceValid(this))
        {
            return;
        }

        if (result.Content is not { } page)
        {
            StatusChanged?.Invoke(result.Failure!.Message, true);
            return;
        }

        _page = page;
        Refresh();
    }

    private MarketSearch DescribeSearch()
    {
        return new MarketSearch(
            _searchEdit.Text.Trim(),
            _slotOption.Selected > 0 ? Slots[_slotOption.Selected - 1] : null,
            _rarityOption.Selected > 0 ? _services.Catalog.Rarities[_rarityOption.Selected - 1].Id : null,
            Orders[Math.Max(0, _orderOption.Selected)].Order,
            _pageIndex);
    }

    private void RefreshWhenVisible()
    {
        if (IsVisibleInTree())
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        for (var rowIndex = 0; rowIndex < _rows.Count; rowIndex++)
        {
            if (rowIndex >= _page.Offers.Count)
            {
                _rows[rowIndex].Visible = false;
                continue;
            }

            DisplayOffer(_rows[rowIndex], _page.Offers[rowIndex]);
        }

        _previousButton.Disabled = _pageIndex == 0;
        _nextButton.Disabled = !_page.HasNextPage;
        _pageLabel.Text = _page.Offers.Count == 0 ? "Nenhum anúncio encontrado" : $"Página {_pageIndex + 1}";
    }

    private void DisplayOffer(MarketRow row, MarketOffer offer)
    {
        var detail = $"de {offer.SellerName}  •  {MarketTexts.DescribeTimeLeft(offer.ExpiresAt)}";
        row.Display(offer.Item, detail, offer.Price, _services.Catalog);
        row.OfferAction(
            _confirmingId == offer.Id ? "Confirmar" : "Comprar",
            () => Buy(offer),
            FindBlockReason(offer));
    }

    private string? FindBlockReason(MarketOffer offer)
    {
        if (offer.IsOwn)
        {
            return "Este anúncio é seu.";
        }

        return offer.Price > _services.Wallet.Gold ? "Você não tem ouro suficiente." : null;
    }

    private async void Buy(MarketOffer offer)
    {
        if (_services.Actions.IsBusy)
        {
            return;
        }

        var itemName = _services.Catalog.GetItem(offer.Item.DefinitionId).Name;
        if (_confirmingId != offer.Id)
        {
            _confirmingId = offer.Id;
            StatusChanged?.Invoke($"Comprar {itemName} por {offer.Price:N0} de ouro? Clique em Confirmar.", false);
            Refresh();
            return;
        }

        var outcome = await _services.Actions.RunAsync(new BuyFromMarket(offer.Id, offer.Price));
        if (!IsInstanceValid(this))
        {
            return;
        }

        StatusChanged?.Invoke(
            outcome.IsCompleted ? $"{itemName} foi para a sua mochila." : outcome.FailureReason, !outcome.IsCompleted);
        Open(_pageIndex);
    }
}
