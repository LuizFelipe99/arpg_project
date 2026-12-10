using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using Godot;

namespace ArpgBase.Interface;

public partial class MerchantPanel : PanelContainer, IItemReceiver
{
    private const string DefaultStatus = "Clique em um item para comprar. Clique na mochila para vender.";

    private static readonly Vector2 StockSlotSize = new(64f, 64f);
    private static readonly Vector2 SoldSlotSize = new(48f, 48f);

    private readonly List<PricedSlot> _stockSlots = [];
    private readonly List<PricedSlot> _soldSlots = [];
    private readonly Dictionary<PotionDefinition, Button> _potionButtons = [];
    private readonly Label _statusLabel = CreateText(DefaultStatus);

    private Merchant _merchant = null!;
    private AccountWallet _wallet = null!;
    private GameCatalog _catalog = null!;
    private ItemTooltip _tooltip = null!;

    public event Action? ReservationsChanged;

    public bool IsReceiving => Visible;
    public string InventoryHint => "Clique: vender";

    public void Initialize(Merchant merchant, AccountWallet wallet, GameCatalog catalog, ItemTooltip tooltip)
    {
        _merchant = merchant;
        _wallet = wallet;
        _catalog = catalog;
        _tooltip = tooltip;
        BuildContent();
        merchant.Changed += Refresh;
        wallet.Changed += Refresh;
        VisibilityChanged += HandleVisibility;
    }

    public bool Reserves(ItemInstance item) => false;

    public void Receive(ItemInstance item)
    {
        var price = _merchant.GetSalePrice(item);
        ShowResult(_merchant.Sell(item), $"Vendido por {price:N0} de ouro.");
    }

    private static Label CreateText(string text)
    {
        var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", 13);
        return label;
    }

    private void BuildContent()
    {
        var header = new PanelHeader();
        header.Initialize("Mercadora", () => Visible = false);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 8);
        content.AddChild(header);
        content.AddChild(CreateText("À venda (muda quando você volta de um mapa)"));
        content.AddChild(CreateSlotRow(_stockSlots, _catalog.Economy.StockSize, StockSlotSize, 3f));
        content.AddChild(CreatePotionRow());
        content.AddChild(CreateText("Vendidos nesta visita (clique para desfazer)"));
        content.AddChild(CreateSlotRow(_soldSlots, Merchant.RepurchaseCapacity, SoldSlotSize, 2f));
        content.AddChild(_statusLabel);
        AddChild(content);
    }

    private HBoxContainer CreateSlotRow(List<PricedSlot> slots, int slotCount, Vector2 slotSize, float iconScale)
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        for (var slotIndex = 0; slotIndex < slotCount; slotIndex++)
        {
            var slot = new PricedSlot();
            slot.Initialize(slotSize, iconScale, Buy, _tooltip);
            slots.Add(slot);
            row.AddChild(slot);
        }

        return row;
    }

    private HBoxContainer CreatePotionRow()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        foreach (var potion in _catalog.Potions)
        {
            var potionButton = new Button
            {
                Icon = GD.Load<Texture2D>(potion.IconPath),
                FocusMode = FocusModeEnum.None,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(0f, 36f)
            };
            potionButton.AddThemeFontSizeOverride("font_size", 13);
            potionButton.Pressed += () => BuyPotion(potion);
            _potionButtons[potion] = potionButton;
            row.AddChild(potionButton);
        }

        return row;
    }

    private void Buy(ItemInstance item)
    {
        var price = _merchant.GetPurchasePrice(item);
        ShowResult(_merchant.Buy(item), $"Comprado por {price:N0} de ouro.");
    }

    private void BuyPotion(PotionDefinition potion)
    {
        var price = _merchant.GetPotionPrice(potion);
        ShowResult(_merchant.BuyPotion(potion), $"{potion.Name} comprada por {price:N0} de ouro.");
    }

    private void ShowResult(MerchantResult result, string completedStatus)
    {
        _statusLabel.Text = result switch
        {
            MerchantResult.Completed => completedStatus,
            MerchantResult.NotEnoughGold => "Você não tem ouro suficiente.",
            MerchantResult.NoRoom => "Não cabe mais nada. Libere espaço primeiro.",
            _ => "Não foi possível salvar. Nada mudou."
        };
    }

    private void HandleVisibility()
    {
        _tooltip.DescribePrice = Visible ? DescribePrice : null;
        if (Visible)
        {
            _statusLabel.Text = DefaultStatus;
            Refresh();
        }
        else
        {
            _merchant.EndVisit();
        }

        ReservationsChanged?.Invoke();
    }

    private string DescribePrice(ItemInstance item)
    {
        var isForSale = _merchant.Stock.Contains(item) || _merchant.SoldItems.Contains(item);
        return isForSale
            ? $"Custa {_merchant.GetPurchasePrice(item):N0} de ouro"
            : $"Vende por {_merchant.GetSalePrice(item):N0} de ouro";
    }

    private void Refresh()
    {
        if (!Visible)
        {
            return;
        }

        DisplayItems(_stockSlots, _merchant.Stock);
        DisplayItems(_soldSlots, _merchant.SoldItems);
        foreach (var (potion, potionButton) in _potionButtons)
        {
            var price = _merchant.GetPotionPrice(potion);
            potionButton.Text = $"{potion.Name}  {price:N0}";
            potionButton.Disabled = price > _wallet.Gold;
        }
    }

    private void DisplayItems(List<PricedSlot> slots, IReadOnlyList<ItemInstance> items)
    {
        for (var slotIndex = 0; slotIndex < slots.Count; slotIndex++)
        {
            var item = items.ElementAtOrDefault(slotIndex);
            var price = item is null ? 0L : _merchant.GetPurchasePrice(item);
            slots[slotIndex].Display(item, price, _wallet.Gold, _catalog);
        }
    }
}
