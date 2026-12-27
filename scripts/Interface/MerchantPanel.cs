using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using Godot;

namespace ArpgBase.Interface;

public partial class MerchantPanel : PanelContainer, IItemReceiver
{
    private const int SoldColumnCount = 8;
    private const int EffectPotionColumnCount = 2;
    private const float TextWidth = 430f;
    private static string DefaultStatus => Localize("Clique em um item para comprar. Clique na mochila para vender.");

    private static readonly Vector2 StockSlotSize = new(64f, 64f);
    private static readonly Vector2 SoldSlotSize = new(48f, 48f);
    private static readonly Vector2 SoldAreaSize = new(0f, 74f);

    private readonly List<PricedSlot> _stockSlots = [];
    private readonly List<PricedSlot> _soldSlots = [];
    private readonly Dictionary<PotionDefinition, Button> _potionButtons = [];
    private readonly Dictionary<EffectPotionDefinition, Button> _effectPotionButtons = [];
    private readonly Button _bulkSaleButton = new() { FocusMode = FocusModeEnum.None };
    private readonly Label _statusLabel = CreateText(DefaultStatus);
    private readonly OptionButton _fragmentBossOption = new() { FocusMode = FocusModeEnum.None };
    private readonly Button _fragmentExchangeButton = new() { FocusMode = FocusModeEnum.None };
    private readonly HBoxContainer _fragmentRow = new();
    private readonly List<string> _fragmentBossIds = [];
    private readonly CheckButton _gemRemovalToggle = new()
    {
        Text = Localize("Retirar gemas em vez de vender"),
        FocusMode = FocusModeEnum.None
    };

    private Merchant _merchant = null!;
    private IActionRunner _actions = null!;
    private AccountWallet _wallet = null!;
    private GameCatalog _catalog = null!;
    private ItemTooltip _tooltip = null!;

    public event Action? ReservationsChanged;

    public bool IsReceiving => Visible;
    public string InventoryHint => _gemRemovalToggle.ButtonPressed
        ? Localize("Clique: retirar as gemas do item (a gema e o item continuam inteiros)")
        : Localize("Clique: vender");

    public void Initialize(Merchant merchant, AccountWallet wallet, GameCatalog catalog, IActionRunner actions, ItemTooltip tooltip)
    {
        _actions = actions;
        _merchant = merchant;
        _wallet = wallet;
        _catalog = catalog;
        _tooltip = tooltip;
        BuildContent();
        var frameRefresh = new FrameRefresh(this, Refresh);
        merchant.Changed += frameRefresh.Request;
        merchant.CustomerChanged += frameRefresh.Request;
        wallet.Changed += frameRefresh.Request;
        VisibilityChanged += HandleVisibility;
    }

    public bool Reserves(ItemInstance item) => false;

    public bool RefusesLockedItems => !_gemRemovalToggle.ButtonPressed;

    public void Receive(ItemInstance item)
    {
        if (_gemRemovalToggle.ButtonPressed)
        {
            RemoveGems(item);
            return;
        }

        var price = _merchant.GetSalePrice(item);
        Trade(new SellItems([item.Id]), Localize($"Vendido por {price:N0} de ouro."));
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
        header.Initialize(Localize("Mercadora"), () => Visible = false);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 8);
        content.AddChild(header);
        content.AddChild(CreateText(Localize("À venda (muda quando você volta de um mapa)")));
        content.AddChild(CreateStockRow());
        content.AddChild(CreatePotionRow());
        content.AddChild(CreateText(Localize("Poções de efeito (compra permanente, recarregam com abates)")));
        content.AddChild(CreateEffectPotionGrid());
        content.AddChild(_bulkSaleButton);
        content.AddChild(CreateGemRemovalToggle());
        content.AddChild(CreateFragmentRow());
        content.AddChild(CreateText(Localize("Vendidos nesta visita (clique para desfazer)")));
        content.AddChild(CreateSoldArea());
        _statusLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _statusLabel.CustomMinimumSize = new Vector2(TextWidth, 0f);
        content.AddChild(_statusLabel);
        AddChild(content);
        _bulkSaleButton.Pressed += SellInBulk;
    }

    private HBoxContainer CreateFragmentRow()
    {
        var titleLabel = new Label { Text = Localize("Fragmentos:") };
        titleLabel.AddThemeFontSizeOverride("font_size", 13);
        _fragmentBossOption.AddThemeFontSizeOverride("font_size", 13);
        _fragmentBossOption.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _fragmentBossOption.ItemSelected += _ => RefreshFragmentButton();
        _fragmentExchangeButton.AddThemeFontSizeOverride("font_size", 13);
        _fragmentExchangeButton.Pressed += ExchangeFragments;
        _fragmentRow.AddThemeConstantOverride("separation", 6);
        _fragmentRow.AddChild(titleLabel);
        _fragmentRow.AddChild(_fragmentBossOption);
        _fragmentRow.AddChild(_fragmentExchangeButton);
        return _fragmentRow;
    }

    private void RefreshFragments()
    {
        var previousBossId = _fragmentBossOption.Selected >= 0 && _fragmentBossOption.Selected < _fragmentBossIds.Count
            ? _fragmentBossIds[_fragmentBossOption.Selected]
            : null;
        _fragmentBossIds.Clear();
        _fragmentBossIds.AddRange(_merchant.ListFragmentBosses());
        _fragmentRow.Visible = _fragmentBossIds.Count > 0;
        _fragmentBossOption.Clear();
        foreach (var bossId in _fragmentBossIds)
        {
            var fragmentCount = _merchant.CountFragments(bossId);
            _fragmentBossOption.AddItem($"{_catalog.GetEnemy(bossId).Name} ({fragmentCount})");
        }

        var selectedIndex = previousBossId is null ? 0 : Math.Max(0, _fragmentBossIds.IndexOf(previousBossId));
        if (_fragmentBossIds.Count > 0)
        {
            _fragmentBossOption.Select(selectedIndex);
        }

        RefreshFragmentButton();
    }

    private void RefreshFragmentButton()
    {
        var requiredCount = _catalog.UniqueRules.FragmentsPerExchange;
        _fragmentExchangeButton.Text = Localize($"Trocar {requiredCount} por um único");
        var selectedIndex = _fragmentBossOption.Selected;
        _fragmentExchangeButton.Disabled = selectedIndex < 0
            || selectedIndex >= _fragmentBossIds.Count
            || _merchant.CountFragments(_fragmentBossIds[selectedIndex]) < requiredCount;
    }

    private async void ExchangeFragments()
    {
        if (_actions.IsBusy)
        {
            return;
        }

        var selectedIndex = _fragmentBossOption.Selected;
        if (selectedIndex < 0 || selectedIndex >= _fragmentBossIds.Count)
        {
            return;
        }

        var outcome = await _actions.RunAsync(new ExchangeFragments(_fragmentBossIds[selectedIndex]));
        _statusLabel.Text = outcome.MerchantResult switch
        {
            MerchantResult.Completed => Localize("Item único trocado. Confira a mochila."),
            MerchantResult.NoRoom => Localize("Sua mochila está cheia."),
            _ => Localize("Não há fragmentos suficientes ou nenhum item deste chefe serve na sua classe.")
        };
    }

    private CheckButton CreateGemRemovalToggle()
    {
        _gemRemovalToggle.AddThemeFontSizeOverride("font_size", 13);
        _gemRemovalToggle.TooltipText =
            Localize($"Custa {_catalog.GemRules.SocketRemovalGoldCost:N0} ouro por gema. A gema volta para a sua bolsa.");
        _gemRemovalToggle.Toggled += _ => ReservationsChanged?.Invoke();
        return _gemRemovalToggle;
    }

    private async void RemoveGems(ItemInstance item)
    {
        if (_actions.IsBusy)
        {
            return;
        }

        var price = _merchant.GetGemRemovalPrice(item);
        if (price == 0)
        {
            _statusLabel.Text = Localize("Este item não tem gemas.");
            return;
        }

        var outcome = await _actions.RunAsync(new RemoveGems(item.Id));
        _statusLabel.Text = outcome.MerchantResult switch
        {
            MerchantResult.Completed => Localize($"Gemas retiradas por {price:N0} de ouro."),
            MerchantResult.NotEnoughGold => Localize($"Falta ouro: custa {price:N0}."),
            MerchantResult.NoRoom => Localize("Sua bolsa de gemas está cheia."),
            _ => Localize("Não foi possível retirar as gemas.")
        };
    }

    private HBoxContainer CreateStockRow()
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        FillWithSlots(row, _stockSlots, _catalog.Economy.StockSize, StockSlotSize);
        return row;
    }

    private ScrollContainer CreateSoldArea()
    {
        var grid = new GridContainer { Columns = SoldColumnCount };
        FillWithSlots(grid, _soldSlots, Merchant.RepurchaseCapacity, SoldSlotSize);
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = SoldAreaSize,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        scroll.AddChild(grid);
        return scroll;
    }

    private void FillWithSlots(
        Container container,
        List<PricedSlot> slots,
        int slotCount,
        Vector2 slotSize)
    {
        for (var slotIndex = 0; slotIndex < slotCount; slotIndex++)
        {
            var slot = new PricedSlot();
            slot.Initialize(slotSize, Buy, _tooltip);
            slots.Add(slot);
            container.AddChild(slot);
        }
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

    private GridContainer CreateEffectPotionGrid()
    {
        var grid = new GridContainer { Columns = EffectPotionColumnCount };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 6);
        foreach (var potion in _catalog.EffectPotions.Potions)
        {
            var potionButton = new Button
            {
                Icon = GD.Load<Texture2D>(potion.IconPath),
                FocusMode = FocusModeEnum.None,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(0f, 36f),
                TooltipText = Localize($"{EffectPotionTexts.DescribeEffect(potion)} por {potion.Duration:0} s")
            };
            potionButton.AddThemeFontSizeOverride("font_size", 13);
            potionButton.Pressed += () => BuyEffectPotion(potion);
            _effectPotionButtons[potion] = potionButton;
            grid.AddChild(potionButton);
        }

        return grid;
    }

    private void BuyEffectPotion(EffectPotionDefinition potion)
    {
        Trade(
            new BuyEffectPotion(potion.Id),
            Localize($"{potion.Name} comprada por {potion.Price:N0} de ouro. Escolha o espaço dela no inventário (I)."));
    }

    private void Buy(ItemInstance item)
    {
        var price = _merchant.GetPurchasePrice(item);
        Trade(new BuyItem(item.Id), Localize($"Comprado por {price:N0} de ouro."));
    }

    private void BuyPotion(PotionDefinition potion)
    {
        var price = _merchant.GetPotionPrice(potion);
        Trade(new BuyPotion(potion.Type), Localize($"{potion.Name} comprada por {price:N0} de ouro."));
    }

    private void SellInBulk()
    {
        var items = _merchant.FindBulkItems();
        var total = items.Sum(_merchant.GetSalePrice);
        Trade(new SellItems(items.Select(item => item.Id).ToList()), Localize($"{items.Count} itens vendidos por {total:N0} de ouro."));
    }

    private void RefreshBulkSale()
    {
        var items = _merchant.FindBulkItems();
        var rarityNames = _catalog.Rarities.Where(rarity => rarity.IsSoldInBulk).Select(rarity => rarity.Name);
        _bulkSaleButton.Text = Localize($"Vender tudo: {string.Join(Localize(" e "), rarityNames)}"
            + $"  ({items.Count} itens, {items.Sum(_merchant.GetSalePrice):N0} de ouro)");
        _bulkSaleButton.Disabled = items.Count == 0;
    }

    private async void Trade(GameAction action, string completedStatus)
    {
        if (_actions.IsBusy)
        {
            return;
        }

        var outcome = await _actions.RunAsync(action);
        _statusLabel.Text = outcome.MerchantResult switch
        {
            MerchantResult.Completed => completedStatus,
            MerchantResult.NotEnoughGold => Localize("Você não tem ouro suficiente."),
            MerchantResult.NoRoom => Localize("Não cabe mais nada. Libere espaço primeiro."),
            _ => Localize("Não deu certo. Nada mudou.")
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
            _gemRemovalToggle.ButtonPressed = false;
            EndVisit();
        }

        ReservationsChanged?.Invoke();
    }

    private void EndVisit()
    {
        if (_merchant.SoldItems.Count > 0)
        {
            _actions.RunAsync(new EndMerchantVisit());
        }
    }

    private string DescribePrice(ItemInstance item)
    {
        var isForSale = _merchant.Stock.Contains(item) || _merchant.SoldItems.Contains(item);
        return isForSale
            ? Localize($"Custa {_merchant.GetPurchasePrice(item):N0} de ouro")
            : Localize($"Vende por {_merchant.GetSalePrice(item):N0} de ouro");
    }

    private void Refresh()
    {
        if (!Visible)
        {
            return;
        }

        RefreshFragments();

        DisplayItems(_stockSlots, _merchant.Stock);
        DisplayItems(_soldSlots, _merchant.SoldItems);
        DisplaySoldRows();
        RefreshBulkSale();
        foreach (var (potion, potionButton) in _potionButtons)
        {
            var price = _merchant.GetPotionPrice(potion);
            var carried = $"{_merchant.CountPotions(potion)}/{_merchant.GetPotionCapacity(potion)}";
            potionButton.Text = $"{potion.Name}  {carried}  ·  {price:N0}";
            potionButton.Disabled = price > _wallet.Gold || !_merchant.CanCarryMore(potion);
        }

        foreach (var (potion, potionButton) in _effectPotionButtons)
        {
            var isOwned = _merchant.OwnsEffectPotion(potion);
            potionButton.Text = isOwned ? Localize($"{potion.Name}  ·  já tem") : $"{potion.Name}  ·  {potion.Price:N0}";
            potionButton.Disabled = isOwned || potion.Price > _wallet.Gold;
        }
    }

    private void DisplaySoldRows()
    {
        var usedRowCount = Math.Max(1, Mathf.CeilToInt(_merchant.SoldItems.Count / (float)SoldColumnCount));
        for (var slotIndex = 0; slotIndex < _soldSlots.Count; slotIndex++)
        {
            _soldSlots[slotIndex].Visible = slotIndex < usedRowCount * SoldColumnCount;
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
