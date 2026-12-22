using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class GemPanel : PanelContainer, IItemReceiver, ICurrencyReceiver
{
    private const int UpgradeRequiredCount = 3;
    private const int GemColumnCount = 8;
    private const string MutedColorHex = "9c95a8";
    private const string NoGemsText = "Você ainda não tem gemas. Elas caem de monstros, mais de elites e chefes.";

    private static readonly Vector2 SelectedSlotSize = new(84f, 84f);
    private static readonly Vector2 GemButtonSize = new(54f, 54f);

    private readonly ItemSlotButton _selectedSlot = new();
    private readonly RichTextLabel _socketLabel = new();
    private readonly GridContainer _gemGrid = new() { Columns = GemColumnCount };
    private readonly Label _emptyGemsLabel = new() { Text = NoGemsText };
    private readonly RichTextLabel _previewLabel = new();
    private readonly Button _socketButton = new() { Text = "Engastar", FocusMode = FocusModeEnum.None };
    private readonly Button _upgradeButton = new() { FocusMode = FocusModeEnum.None };
    private readonly Label _statusLabel = new() { HorizontalAlignment = HorizontalAlignment.Center };

    private Character _character = null!;
    private GameCatalog _catalog = null!;
    private AccountWallet _wallet = null!;
    private Action _saveCharacter = null!;
    private GemSocketer _socketer = null!;
    private ItemInstance? _selectedItem;
    private GemDefinition? _selectedGem;

    public event Action? ReservationsChanged;
    public event Action<ItemInstance>? ItemModified;

    public bool IsReceiving => Visible;
    public string InventoryHint => "Clique: escolher o item para engastar";
    public string CurrencyHint => "Clique: escolher esta gema";

    public void Initialize(
        Character character,
        GameCatalog catalog,
        AccountWallet wallet,
        Action saveCharacter,
        ItemTooltip tooltip,
        PanelTabs tabs)
    {
        _character = character;
        _catalog = catalog;
        _wallet = wallet;
        _saveCharacter = saveCharacter;
        _socketer = new GemSocketer(catalog);
        _selectedSlot.Initialize(SelectedSlotSize);
        _selectedSlot.PrimaryClicked += Receive;
        _selectedSlot.Hovered += tooltip.Track;
        BuildContent(tabs);
        character.Changed += HandleCharacterChange;
        wallet.Changed += Refresh;
        VisibilityChanged += Reset;
    }

    public bool Reserves(ItemInstance item) => item == _selectedItem;

    public void Receive(ItemInstance item)
    {
        _selectedItem = item == _selectedItem ? null : item;
        _statusLabel.Text = string.Empty;
        Refresh();
        ReservationsChanged?.Invoke();
    }

    public void Prepare(ItemInstance item, string currencyId)
    {
        _selectedItem = item;
        _statusLabel.Text = string.Empty;
        Refresh();
        ReservationsChanged?.Invoke();
        ReceiveCurrency(currencyId, false);
    }

    public void ReceiveCurrency(string currencyId, bool isMovingAll)
    {
        if (_catalog.FindGem(currencyId) is not { } gem || gem == _selectedGem)
        {
            return;
        }

        SelectGem(gem);
    }

    private void BuildContent(PanelTabs tabs)
    {
        var header = new PanelHeader();
        header.Initialize("Bancada de Forja", () => Visible = false);
        _socketLabel.BbcodeEnabled = true;
        _socketLabel.FitContent = true;
        _socketLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _socketLabel.AddThemeFontSizeOverride("normal_font_size", 13);
        var selectionRow = new HBoxContainer();
        selectionRow.AddThemeConstantOverride("separation", 14);
        selectionRow.AddChild(_selectedSlot);
        selectionRow.AddChild(_socketLabel);
        _gemGrid.AddThemeConstantOverride("h_separation", 4);
        _gemGrid.AddThemeConstantOverride("v_separation", 4);
        _emptyGemsLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _emptyGemsLabel.Modulate = new Color(1f, 1f, 1f, 0.6f);
        _previewLabel.BbcodeEnabled = true;
        _previewLabel.FitContent = true;
        _previewLabel.CustomMinimumSize = new Vector2(430f, 60f);
        _previewLabel.AddThemeFontSizeOverride("normal_font_size", 13);
        _statusLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _statusLabel.AddThemeFontSizeOverride("font_size", 13);
        _socketButton.CustomMinimumSize = new Vector2(0f, 38f);
        _socketButton.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _socketButton.Pressed += SocketSelectedGem;
        _upgradeButton.CustomMinimumSize = new Vector2(0f, 38f);
        _upgradeButton.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _upgradeButton.Pressed += UpgradeSelectedGem;
        var actionRow = new HBoxContainer();
        actionRow.AddThemeConstantOverride("separation", 8);
        actionRow.AddChild(_socketButton);
        actionRow.AddChild(_upgradeButton);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 8);
        content.AddChild(header);
        content.AddChild(tabs);
        content.AddChild(selectionRow);
        content.AddChild(CreateSectionTitle("Suas gemas"));
        content.AddChild(_gemGrid);
        content.AddChild(_emptyGemsLabel);
        content.AddChild(_previewLabel);
        content.AddChild(actionRow);
        content.AddChild(_statusLabel);
        AddChild(content);
    }

    private static Label CreateSectionTitle(string text)
    {
        var titleLabel = new Label { Text = text, Modulate = new Color(0.93f, 0.72f, 0.28f) };
        titleLabel.AddThemeFontSizeOverride("font_size", 14);
        return titleLabel;
    }

    private void HandleCharacterChange()
    {
        if (_selectedItem is not null && !_character.Inventory.Contains(_selectedItem))
        {
            _selectedItem = null;
            ReservationsChanged?.Invoke();
        }

        if (_selectedGem is not null && _character.Gems.Count(_selectedGem.Id) == 0)
        {
            _selectedGem = null;
        }

        Refresh();
    }

    private void Reset()
    {
        _selectedItem = null;
        _selectedGem = null;
        _statusLabel.Text = string.Empty;
        Refresh();
        ReservationsChanged?.Invoke();
    }

    private void SelectGem(GemDefinition gem)
    {
        _selectedGem = _selectedGem == gem ? null : gem;
        _statusLabel.Text = string.Empty;
        Refresh();
    }

    private void SocketSelectedGem()
    {
        if (_selectedItem is not { } originalItem || _selectedGem is not { } gem)
        {
            return;
        }

        if (_socketer.Socket(originalItem, gem) is not { } socketedItem
            || !_character.TrySocketGem(originalItem, socketedItem, gem.Id))
        {
            _statusLabel.Text = "Não foi possível engastar. Nada mudou.";
            return;
        }

        _saveCharacter();
        _selectedItem = socketedItem;
        _statusLabel.Text = $"{gem.Name} engastado em {_catalog.GetItem(socketedItem.DefinitionId).Name}.";
        ReservationsChanged?.Invoke();
        ItemModified?.Invoke(socketedItem);
        Refresh();
    }

    private void UpgradeSelectedGem()
    {
        if (_selectedGem is not { } gem || _socketer.FindUpgrade(gem) is not { } upgradedGem)
        {
            return;
        }

        var goldCost = _catalog.GemRules.UpgradeGoldCost;
        if (!_wallet.TryExchange(-goldCost))
        {
            _statusLabel.Text = $"Falta ouro: custa {goldCost:N0}.";
            return;
        }

        if (!_character.TryUpgradeGem(gem.Id, upgradedGem.Id, UpgradeRequiredCount))
        {
            _wallet.TryExchange(goldCost);
            _statusLabel.Text = $"Precisa de {UpgradeRequiredCount} {gem.Name}. O ouro voltou.";
            return;
        }

        _saveCharacter();
        _statusLabel.Text = $"{UpgradeRequiredCount} {gem.Name} viraram 1 {upgradedGem.Name}.";
        _selectedGem = _character.Gems.Count(gem.Id) > 0 ? gem : upgradedGem;
        Refresh();
    }

    private void Refresh()
    {
        if (!Visible)
        {
            return;
        }

        _selectedSlot.Display(_selectedItem, _catalog);
        _socketLabel.Text = DescribeSelectedItem();
        RebuildGemGrid();
        _previewLabel.Text = DescribePreview();
        _socketButton.Disabled = FindSocketBlocker() is not null;
        RefreshUpgradeButton();
    }

    private void RebuildGemGrid()
    {
        foreach (var child in _gemGrid.GetChildren())
        {
            child.QueueFree();
        }

        var ownedGems = _catalog.Gems.Where(gem => _character.Gems.Count(gem.Id) > 0).ToList();
        _emptyGemsLabel.Visible = ownedGems.Count == 0;
        foreach (var gem in ownedGems)
        {
            _gemGrid.AddChild(CreateGemButton(gem));
        }
    }

    private Button CreateGemButton(GemDefinition gem)
    {
        var count = _character.Gems.Count(gem.Id);
        var gemButton = new Button
        {
            Icon = GD.Load<Texture2D>(gem.IconPath),
            ExpandIcon = true,
            Text = $"{count}",
            ToggleMode = true,
            ButtonPressed = gem == _selectedGem,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = GemButtonSize,
            IconAlignment = HorizontalAlignment.Center,
            VerticalIconAlignment = VerticalAlignment.Top,
            TooltipText = $"{gem.Name} ×{count}\n{StatFormatter.GetLabel(gem.Type.Stat)}",
            TextureFilter = TextureFilterEnum.LinearWithMipmaps
        };
        gemButton.AddThemeFontSizeOverride("font_size", 11);
        gemButton.Pressed += () => SelectGem(gem);
        return gemButton;
    }

    private string DescribeSelectedItem()
    {
        if (_selectedItem is not { } item)
        {
            return $"[color=#{MutedColorHex}]Clique em um item da mochila para ver os encaixes.\n"
                + "Itens equipados precisam ser tirados antes. Para tirar gemas, fale com a mercadora.[/color]";
        }

        var definition = _catalog.GetItem(item.DefinitionId);
        var rarity = _catalog.GetRarity(item.RarityId);
        var socketLines = item.SocketedGems
            .Select(gem => $"[color=#{_catalog.FindGem(gem.GemId)?.ColorHex ?? "ffffff"}]{_catalog.FindGem(gem.GemId)?.Name ?? "Gema"}[/color]: "
                + StatFormatter.Describe(gem.Roll))
            .Concat(Enumerable.Repeat($"[color=#{MutedColorHex}]encaixe vazio[/color]", item.FreeSocketCount));
        var socketsText = item.SocketCount == 0 ? $"[color=#{MutedColorHex}]Sem encaixes[/color]" : string.Join("\n", socketLines);
        return $"[color=#{rarity.ColorHex}]{definition.Name}[/color]  "
            + $"[color=#{MutedColorHex}]{item.SocketedGems.Count}/{item.SocketCount} encaixes[/color]\n{socketsText}";
    }

    private string DescribePreview()
    {
        if (_selectedGem is not { } gem)
        {
            return $"[color=#{MutedColorHex}]Escolha uma gema para ver o bônus antes de engastar.[/color]";
        }

        var upgradeLine = _socketer.FindUpgrade(gem) is { } upgradedGem
            ? $"\n[color=#{MutedColorHex}]Melhorar: {UpgradeRequiredCount} {gem.Name} viram 1 {upgradedGem.Name}.[/color]"
            : $"\n[color=#{MutedColorHex}]Esta já é a qualidade máxima.[/color]";
        if (_selectedItem is not { } item)
        {
            return $"[color=#{gem.ColorHex}]{gem.Name}[/color]: {StatFormatter.GetLabel(gem.Type.Stat)}{upgradeLine}";
        }

        var blocker = FindSocketBlocker();
        var bonusLine = $"[color=#{gem.ColorHex}]{gem.Name}[/color] neste item: "
            + $"[color=#7fe08a]{StatFormatter.Describe(_socketer.CalculateRoll(item, gem))}[/color]";
        return blocker is null ? bonusLine + upgradeLine : $"{bonusLine}\n[color=#ff7a6b]{blocker}[/color]{upgradeLine}";
    }

    private string? FindSocketBlocker()
    {
        if (_selectedItem is not { } item || _selectedGem is not { } gem)
        {
            return "Escolha o item e a gema.";
        }

        if (_character.Gems.Count(gem.Id) == 0)
        {
            return "Você não tem esta gema.";
        }

        return _socketer.FindSocketRejection(item);
    }

    private void RefreshUpgradeButton()
    {
        var goldCost = _catalog.GemRules.UpgradeGoldCost;
        _upgradeButton.Text = $"Melhorar {UpgradeRequiredCount} → 1  ({goldCost:N0} ouro)";
        _upgradeButton.Disabled = _selectedGem is not { } gem
            || _socketer.FindUpgrade(gem) is null
            || _character.Gems.Count(gem.Id) < UpgradeRequiredCount
            || _wallet.Gold < goldCost;
    }
}
