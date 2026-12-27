using ArpgBase.Accounts;
using ArpgBase.Actions;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class MarketBuyPage : VBoxContainer
{
    private const double SearchDelaySeconds = 0.4d;
    private const float RowHeight = 50f;

    private static readonly EquipmentSlot[] Slots = Enum.GetValues<EquipmentSlot>();
    private static (MarketOrder Order, string Name)[] Orders =>
    [
        (MarketOrder.Newest, Localize("Mais novos")),
        (MarketOrder.Cheapest, Localize("Menor preço")),
        (MarketOrder.MostExpensive, Localize("Maior preço")),
        (MarketOrder.HighestLevel, Localize("Maior nível"))
    ];

    private readonly LineEdit _searchEdit = new()
    {
        PlaceholderText = Localize("Buscar: nome, tipo, classe ou atributo"),
        ClearButtonEnabled = true,
        MaxLength = MarketRules.MaximumSearchLength
    };

    private readonly Godot.Timer _searchTimer = new() { OneShot = true, WaitTime = SearchDelaySeconds };
    private readonly LatestRequest _searchRequest = new();
    private readonly List<MarketRow> _rows = [];
    private readonly Label _pageLabel = new()
    {
        HorizontalAlignment = HorizontalAlignment.Center,
        SizeFlagsHorizontal = SizeFlags.ExpandFill
    };

    private OptionButton _slotOption = null!;
    private OptionButton _rarityOption = null!;
    private OptionButton _orderOption = null!;
    private Button _previousButton = null!;
    private Button _nextButton = null!;
    private MarketServices _services = null!;
    private MarketPage _page = new([], false);
    private int _pageIndex;
    private bool _isBuying;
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

    private HBoxContainer CreateFilterRow()
    {
        var rarities = _services.Catalog.Rarities.Select(rarity => rarity.Name);
        _slotOption = MarketControls.CreateOption(
            Slots.Select(SlotNames.DescribeSingular).Prepend(Localize("Todos os tipos")), SearchFromStart);
        _rarityOption = MarketControls.CreateOption(rarities.Prepend(Localize("Todas as raridades")), SearchFromStart);
        _orderOption = MarketControls.CreateOption(Orders.Select(order => order.Name), SearchFromStart);
        return MarketControls.CreateRow(_slotOption, _rarityOption, _orderOption);
    }

    private VBoxContainer CreateRows(ItemTooltip tooltip)
    {
        var pageSize = _services.Catalog.Market.PageSize;
        var list = new VBoxContainer { CustomMinimumSize = new Vector2(0f, pageSize * RowHeight) };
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
        _previousButton = MarketControls.CreateButton(Localize("Anterior"), () => Open(_pageIndex - 1));
        _nextButton = MarketControls.CreateButton(Localize("Próxima"), () => Open(_pageIndex + 1));
        var refreshButton = MarketControls.CreateButton(Localize("Atualizar"), () => Open(_pageIndex));
        return MarketControls.CreateRow(_previousButton, _pageLabel, refreshButton, _nextButton);
    }

    private async void Open(int pageIndex)
    {
        _pageIndex = Math.Max(0, pageIndex);
        _confirmingId = null;
        ShowSearching();
        var search = DescribeSearch();
        var result = await _searchRequest.RunAsync(
            cancellationToken => _services.Market.SearchAsync(search, cancellationToken));
        if (result is null || !IsInstanceValid(this))
        {
            return;
        }

        if (result.Content is not { } page)
        {
            Refresh();
            StatusChanged?.Invoke(result.Failure!.Message, true);
            return;
        }

        if (page.Offers.Count == 0 && _pageIndex > 0)
        {
            Open(_pageIndex - 1);
            return;
        }

        _page = page;
        Refresh();
    }

    private void ShowSearching()
    {
        _previousButton.Disabled = true;
        _nextButton.Disabled = true;
        _pageLabel.Text = Localize("Buscando...");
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
        _pageLabel.Text = _page.Offers.Count == 0 ? Localize("Nenhum anúncio encontrado") : Localize($"Página {_pageIndex + 1}");
    }

    private void DisplayOffer(MarketRow row, MarketOffer offer)
    {
        var detail = Localize($"de {offer.SellerName}  •  {MarketTexts.DescribeTimeLeft(offer.ExpiresAt)}");
        row.Display(offer.Item, detail, offer.Price, _services.Catalog);
        row.OfferAction(
            _confirmingId == offer.Id ? Localize("Confirmar") : Localize("Comprar"),
            () => Buy(offer),
            FindBlockReason(offer));
    }

    private string? FindBlockReason(MarketOffer offer)
    {
        if (offer.IsOwn)
        {
            return Localize("Este anúncio é seu.");
        }

        if (_isBuying)
        {
            return Localize("Espere a compra terminar.");
        }

        return offer.Price > _services.Wallet.Gold ? Localize("Você não tem ouro suficiente.") : null;
    }

    private void Buy(MarketOffer offer)
    {
        if (_services.Actions.IsBusy)
        {
            StatusChanged?.Invoke(Localize("Espere o servidor responder."), true);
            return;
        }

        var itemName = _services.Catalog.GetItem(offer.Item.DefinitionId).Name;
        if (_confirmingId != offer.Id)
        {
            _confirmingId = offer.Id;
            StatusChanged?.Invoke(Localize($"Comprar {itemName} por {offer.Price:N0} de ouro? Clique em Confirmar."), false);
            Refresh();
            return;
        }

        CompletePurchase(offer, itemName);
    }

    private async void CompletePurchase(MarketOffer offer, string itemName)
    {
        _isBuying = true;
        Refresh();
        var outcome = await _services.Actions.RunAsync(new BuyFromMarket(offer.Id, offer.Price));
        if (!IsInstanceValid(this))
        {
            return;
        }

        _isBuying = false;
        StatusChanged?.Invoke(
            outcome.IsCompleted ? Localize($"{itemName} foi para a sua mochila.") : outcome.FailureReason, !outcome.IsCompleted);
        Open(_pageIndex);
    }
}
