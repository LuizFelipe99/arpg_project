using ArpgBase.Accounts;
using ArpgBase.Actions;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class MarketBuyPage : VBoxContainer
{
    private const double SearchDelaySeconds = 0.4d;
    private const float RowHeight = 54f;
    private const int ColumnCount = 2;

    private readonly MarketFilterPanel _filterPanel = new();
    private readonly Godot.Timer _searchTimer = new() { OneShot = true, WaitTime = SearchDelaySeconds };
    private readonly LatestRequest _searchRequest = new();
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
    private IReadOnlyList<AffixRequirement> _shownAffixes = [];
    private int _pageIndex;
    private bool _isBuying;
    private Guid? _confirmingId;

    public event Action<string, bool>? StatusChanged;

    public void Initialize(MarketServices services, ItemTooltip tooltip)
    {
        _services = services;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", 6);
        AddChild(_searchTimer);
        _filterPanel.Initialize(services);
        AddChild(_filterPanel);
        AddChild(CreateRows(tooltip));
        AddChild(CreatePageRow());
        _searchTimer.Timeout += SearchFromStart;
        _filterPanel.Typed += () => _searchTimer.Start();
        _filterPanel.Chosen += SearchFromStart;
        var frameRefresh = new FrameRefresh(this, RefreshWhenVisible);
        services.Wallet.Changed += frameRefresh.Request;
        services.Character.Changed += frameRefresh.Request;
    }

    public void SearchFromStart()
    {
        _searchTimer.Stop();
        Open(0);
    }

    private GridContainer CreateRows(ItemTooltip tooltip)
    {
        var pageSize = _services.Catalog.Market.PageSize;
        var rowsPerColumn = Mathf.CeilToInt(pageSize / (float)ColumnCount);
        var list = new GridContainer
        {
            Columns = ColumnCount,
            CustomMinimumSize = new Vector2(0f, rowsPerColumn * RowHeight),
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        list.AddThemeConstantOverride("h_separation", 20);
        list.AddThemeConstantOverride("v_separation", 4);
        for (var rowIndex = 0; rowIndex < pageSize; rowIndex++)
        {
            var row = new MarketRow { Visible = false, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            row.Initialize(tooltip, true);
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
        var search = _filterPanel.Describe(_pageIndex);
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
        _shownAffixes = search.Affixes;
        Refresh();
    }

    private void ShowSearching()
    {
        _previousButton.Disabled = true;
        _nextButton.Disabled = true;
        _pageLabel.Text = Localize("Buscando...");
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
        _pageLabel.Text = _page.Offers.Count == 0 ? Localize("Nenhum item com estes filtros") : Localize($"Página {_pageIndex + 1}");
    }

    private void DisplayOffer(MarketRow row, MarketOffer offer)
    {
        var detail = _shownAffixes.Count > 0
            ? MarketTexts.DescribeAffixes(offer.Item, _shownAffixes)
            : Localize($"de {offer.SellerName}  •  {MarketTexts.DescribeTimeLeft(offer.ExpiresAt)}");
        row.Display(offer.Item, detail, _services.Catalog);
        row.DisplayPrice(offer.Price, offer.CurrencyId, _services.Catalog);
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

        var ownedAmount = MarketBudget.Count(_services, offer.CurrencyId);
        return offer.Price > ownedAmount
            ? Localize($"Você tem {ownedAmount:N0} de {offer.Price:N0}. Cristais guardados no baú não contam.")
            : null;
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
            StatusChanged?.Invoke(Localize(
                $"Comprar {itemName} por {MarketTexts.DescribePrice(offer.Price, offer.CurrencyId, _services.Catalog)}? Clique em Confirmar."), false);
            Refresh();
            return;
        }

        CompletePurchase(offer, itemName);
    }

    private async void CompletePurchase(MarketOffer offer, string itemName)
    {
        _isBuying = true;
        Refresh();
        var outcome = await _services.Actions.RunAsync(new BuyFromMarket(offer.Id, offer.Price, offer.CurrencyId));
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
