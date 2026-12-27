using ArpgBase.Accounts;
using ArpgBase.Actions;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class MarketSellPage : VBoxContainer
{
    private const double InitialPrice = 1000d;

    private static readonly Vector2 ButtonSize = new(110f, 34f);
    private static readonly Vector2 ChosenSlotSize = new(64f, 64f);
    private static readonly Vector2 ListingAreaSize = new(0f, 300f);

    private readonly ItemSlotButton _chosenSlot = new();
    private readonly SpinBox _priceBox = new()
    {
        MinValue = 1d,
        Step = 1d,
        Suffix = Localize("ouro"),
        SizeFlagsHorizontal = SizeFlags.ExpandFill
    };

    private readonly LatestRequest _listingRequest = new();
    private readonly Label _countLabel = new();
    private readonly VBoxContainer _listingList = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly List<MarketRow> _rows = [];

    private MarketServices _services = null!;
    private ItemTooltip _tooltip = null!;
    private OwnMarket _ownMarket = new([]);
    private Button _listButton = null!;
    private Button _collectButton = null!;
    private bool _isRunning;

    public event Action? ChosenItemChanged;
    public event Action<string, bool>? StatusChanged;

    public ItemInstance? ChosenItem { get; private set; }

    public void Initialize(MarketServices services, ItemTooltip tooltip)
    {
        _services = services;
        _tooltip = tooltip;
        _listButton = MarketControls.CreateButton(Localize("Anunciar"), ListItem, ButtonSize);
        _collectButton = MarketControls.CreateButton(string.Empty, CollectSales, ButtonSize);
        AddThemeConstantOverride("separation", 8);
        AddChild(CreateOfferRow());
        AddChild(CreateSummaryRow());
        AddChild(CreateListingArea());
        services.Character.Changed += ForgetMissingItem;
        Refresh();
    }

    public void Choose(ItemInstance? item)
    {
        if (item == ChosenItem)
        {
            return;
        }

        ChosenItem = item;
        Refresh();
        ChosenItemChanged?.Invoke();
    }

    public async void Reload()
    {
        var result = await _listingRequest.RunAsync(_services.Market.ListOwnAsync);
        if (result is null || !IsInstanceValid(this))
        {
            return;
        }

        if (result.Content is not { } ownMarket)
        {
            StatusChanged?.Invoke(result.Failure!.Message, true);
            return;
        }

        _ownMarket = ownMarket;
        Refresh();
    }

    private HBoxContainer CreateOfferRow()
    {
        _chosenSlot.Initialize(ChosenSlotSize);
        _chosenSlot.Hovered += _tooltip.Track;
        _chosenSlot.PrimaryClicked += _ => Choose(null);
        _priceBox.MaxValue = _services.Catalog.Market.MaximumPrice;
        _priceBox.Value = InitialPrice;
        var pricing = new HBoxContainer();
        pricing.AddThemeConstantOverride("separation", 8);
        pricing.AddChild(_priceBox);
        pricing.AddChild(_listButton);
        var hintLabel = new Label
        {
            Text = Localize($"O anúncio dura {_services.Catalog.Market.ListingDays} dias. Você pode retirar o item antes da venda."),
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        hintLabel.AddThemeFontSizeOverride("font_size", 12);
        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        column.AddChild(pricing);
        column.AddChild(hintLabel);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        row.AddChild(_chosenSlot);
        row.AddChild(column);
        return row;
    }

    private HBoxContainer CreateSummaryRow()
    {
        _countLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _countLabel.AddThemeFontSizeOverride("font_size", 13);
        var row = new HBoxContainer();
        row.AddChild(_countLabel);
        row.AddChild(_collectButton);
        return row;
    }

    private ScrollContainer CreateListingArea()
    {
        _listingList.AddThemeConstantOverride("separation", 4);
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = ListingAreaSize,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        scroll.AddChild(_listingList);
        return scroll;
    }

    private void ForgetMissingItem()
    {
        if (ChosenItem is { } item && !_services.Character.Inventory.Contains(item))
        {
            Choose(null);
        }
    }

    private void Refresh()
    {
        _chosenSlot.Display(ChosenItem, _services.Catalog);
        _listButton.Disabled = ChosenItem is null || _isRunning;
        var listedCount = _ownMarket.Listings.Count(listing => !listing.IsSold);
        var gold = _ownMarket.Listings.Where(listing => listing.IsSold).Sum(listing => listing.Price);
        _countLabel.Text = Localize($"Seus anúncios: {listedCount}/{_services.Catalog.Market.MaximumListings}");
        _collectButton.Text = gold > 0L ? Localize($"Receber {gold:N0} de ouro") : Localize("Nada para receber");
        _collectButton.Disabled = gold == 0L || _isRunning;
        DisplayListings();
    }

    private void DisplayListings()
    {
        while (_rows.Count < _ownMarket.Listings.Count)
        {
            var row = new MarketRow();
            row.Initialize(_tooltip);
            _rows.Add(row);
            _listingList.AddChild(row);
        }

        for (var rowIndex = 0; rowIndex < _rows.Count; rowIndex++)
        {
            if (rowIndex >= _ownMarket.Listings.Count)
            {
                _rows[rowIndex].Visible = false;
                continue;
            }

            DisplayListing(_rows[rowIndex], _ownMarket.Listings[rowIndex]);
        }
    }

    private void DisplayListing(MarketRow row, OwnListing listing)
    {
        var detail = listing.IsSold ? Localize("vendido") : MarketTexts.DescribeTimeLeft(listing.ExpiresAt);
        row.Display(listing.Item, detail, listing.Price, _services.Catalog);
        row.OfferAction(
            listing.IsSold ? Localize("Vendido") : Localize("Retirar"),
            () => Withdraw(listing),
            FindBlockReason(listing));
    }

    private string? FindBlockReason(OwnListing listing)
    {
        if (listing.IsSold)
        {
            return Localize("Use Receber para pegar o ouro.");
        }

        return _isRunning ? Localize("Espere o servidor responder.") : null;
    }

    private void ListItem()
    {
        if (ChosenItem is not { } item)
        {
            return;
        }

        _priceBox.Apply();
        var price = (long)_priceBox.Value;
        Run(new ListOnMarket(item.Id, price), Localize($"Anunciado por {price:N0} de ouro."));
    }

    private void Withdraw(OwnListing listing)
    {
        Run(new WithdrawFromMarket(listing.Id), Localize("O item voltou para a sua mochila."));
    }

    private void CollectSales()
    {
        Run(new CollectMarketSales(), Localize("O ouro das vendas foi para a sua conta."));
    }

    private async void Run(MarketAction action, string completedStatus)
    {
        if (_services.Actions.IsBusy)
        {
            StatusChanged?.Invoke(Localize("Espere o servidor responder."), true);
            return;
        }

        _isRunning = true;
        Refresh();
        var outcome = await _services.Actions.RunAsync(action);
        if (!IsInstanceValid(this))
        {
            return;
        }

        _isRunning = false;
        Refresh();
        StatusChanged?.Invoke(outcome.IsCompleted ? completedStatus : outcome.FailureReason, !outcome.IsCompleted);
        Reload();
    }
}
