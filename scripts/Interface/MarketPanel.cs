using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class MarketPanel : PanelContainer, IItemReceiver
{
    private const int BuyTabIndex = 0;
    private const int SellTabIndex = 1;
    private const float MinimumWidth = 620f;
    private static string OfflineText =>
        Localize("O mercado funciona no modo online.\nEntre com uma conta na tela de login para comprar e vender com outros jogadores.");
    private static string DefaultStatus => Localize("Clique em um item da mochila para anunciar.");

    private static readonly Color StatusColor = InterfacePalette.Muted;
    private static readonly Color WarningColor = new(1f, 0.48f, 0.42f);

    private readonly PanelTabs _pageTabs = new();
    private readonly MarketBuyPage _buyPage = new();
    private readonly MarketSellPage _sellPage = new();
    private readonly Label _statusLabel = CreateText();

    private bool _isOnline;

    public event Action? ReservationsChanged;

    public bool IsReceiving => Visible && _isOnline;
    public string InventoryHint => Localize("Clique: anunciar no mercado");
    public bool RefusesLockedItems => true;

    public void Initialize(MarketServices? services, ItemTooltip tooltip)
    {
        CustomMinimumSize = new Vector2(MinimumWidth, 0f);
        var header = new PanelHeader();
        header.Initialize(Localize("Mercado dos jogadores"), Hide);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 8);
        content.AddChild(header);
        AddChild(content);
        content.AddChild(_pageTabs);
        content.AddChild(_buyPage);
        content.AddChild(_sellPage);
        content.AddChild(_statusLabel);
        if (services is null)
        {
            ShowOfflineNotice();
            return;
        }

        _isOnline = true;
        _pageTabs.Initialize([Localize("Comprar"), Localize("Vender")], BuyTabIndex);
        _pageTabs.TabSelected += ShowPage;
        _buyPage.Initialize(services, tooltip);
        _buyPage.StatusChanged += ShowStatus;
        _sellPage.Initialize(services, tooltip);
        _sellPage.StatusChanged += ShowStatus;
        _sellPage.ChosenItemChanged += () => ReservationsChanged?.Invoke();
        VisibilityChanged += HandleVisibility;
    }

    public bool Reserves(ItemInstance item) => item == _sellPage.ChosenItem;

    public void Receive(ItemInstance item)
    {
        ShowPage(SellTabIndex);
        _sellPage.Choose(item);
    }

    private static Label CreateText()
    {
        var label = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(580f, 0f)
        };
        label.AddThemeFontSizeOverride("font_size", 13);
        return label;
    }

    private void ShowOfflineNotice()
    {
        _pageTabs.Visible = false;
        _buyPage.Visible = false;
        _sellPage.Visible = false;
        _statusLabel.Text = OfflineText;
    }

    private void HandleVisibility()
    {
        if (Visible)
        {
            ShowPage(BuyTabIndex);
        }
        else
        {
            _sellPage.Choose(null);
        }

        ReservationsChanged?.Invoke();
    }

    private void ShowPage(int pageIndex)
    {
        _pageTabs.Select(pageIndex);
        _buyPage.Visible = pageIndex == BuyTabIndex;
        _sellPage.Visible = pageIndex == SellTabIndex;
        ShowStatus(DefaultStatus, false);
        if (_buyPage.Visible)
        {
            _buyPage.SearchFromStart();
            return;
        }

        _sellPage.Reload();
    }

    private void ShowStatus(string text, bool isWarning)
    {
        _statusLabel.Text = text;
        _statusLabel.Modulate = isWarning ? WarningColor : StatusColor;
    }
}
