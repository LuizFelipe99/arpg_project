using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class EssencePanel : PanelContainer, IItemReceiver
{
    private const string ChooseItemText = "Clique em um item da mochila e escolha uma essência.\n"
        + "Itens equipados precisam ser tirados antes.";
    private const string ChooseEssenceText = "Escolha uma essência.";
    private const string IrreversibleWarning = "O resultado não pode ser desfeito, mesmo que saia pior.";
    private const string PaymentFailure = "Não foi possível pagar o ouro. Nada mudou.";
    private const string ApplyFailure = "O item ou a essência não estão mais na mochila. O ouro voltou.";
    private const string MutedColorHex = "9c95a8";

    private static readonly Vector2 SelectedSlotSize = new(84f, 84f);
    private static readonly Vector2 EssenceIconSize = new(28f, 28f);
    private static readonly Color WarningColor = new(1f, 0.62f, 0.36f);
    private static readonly Color RejectionColor = new(1f, 0.48f, 0.42f);
    private static readonly Color DetailColor = new(1f, 1f, 1f, 0.6f);

    private readonly ItemSlotButton _selectedSlot = new();
    private readonly Dictionary<EssenceDefinition, (Button Button, Label Detail)> _essenceRows = [];
    private readonly RichTextLabel _previewLabel = new();
    private readonly HBoxContainer _comparisonRow = new();
    private readonly TooltipCard _beforeCard = new();
    private readonly TooltipCard _afterCard = new();
    private readonly Label _statusLabel = new();
    private readonly Button _applyButton = new();

    private Character _character = null!;
    private GameCatalog _catalog = null!;
    private EssenceCrafter _crafter = null!;
    private AccountWallet _wallet = null!;
    private Action _saveCharacter = null!;
    private EssencePreviewDescriber _previewDescriber = null!;
    private ItemDescriber _itemDescriber = null!;
    private ItemInstance? _selectedItem;
    private EssenceDefinition? _selectedEssence;
    private bool _isShowingComparison;

    public event Action? ReservationsChanged;
    public event Action<ItemInstance>? ItemModified;

    public bool IsReceiving => Visible;
    public string InventoryHint => "Clique: escolher o item para a essência";

    public void Initialize(
        Character character,
        GameCatalog catalog,
        EssenceCrafter crafter,
        AccountWallet wallet,
        Action saveCharacter,
        ItemTooltip tooltip,
        PanelTabs tabs)
    {
        _character = character;
        _catalog = catalog;
        _crafter = crafter;
        _wallet = wallet;
        _saveCharacter = saveCharacter;
        _previewDescriber = new EssencePreviewDescriber(catalog, crafter);
        _itemDescriber = new ItemDescriber(catalog);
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
        _isShowingComparison = false;
        _statusLabel.Text = string.Empty;
        Refresh();
        ReservationsChanged?.Invoke();
    }

    private void BuildContent(PanelTabs tabs)
    {
        var header = new PanelHeader();
        header.Initialize("Bancada de Forja", () => Visible = false);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 8);
        content.AddChild(header);
        content.AddChild(tabs);
        content.AddChild(CreateSelectionRow());
        content.AddChild(CreatePreviewArea());
        content.AddChild(CreateWarningLabel());
        content.AddChild(_statusLabel);
        content.AddChild(CreateApplyButton());
        _statusLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _statusLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _statusLabel.AddThemeFontSizeOverride("font_size", 13);
        AddChild(content);
    }

    private HBoxContainer CreateSelectionRow()
    {
        var essenceColumn = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        essenceColumn.AddThemeConstantOverride("separation", 4);
        var essenceGroup = new ButtonGroup { AllowUnpress = true };
        foreach (var essence in _catalog.Essences)
        {
            essenceColumn.AddChild(CreateEssenceButton(essence, essenceGroup));
            essenceColumn.AddChild(CreateEssenceDetail(essence));
        }

        var slotHolder = new CenterContainer();
        slotHolder.AddChild(_selectedSlot);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 14);
        row.AddChild(slotHolder);
        row.AddChild(essenceColumn);
        return row;
    }

    private Button CreateEssenceButton(EssenceDefinition essence, ButtonGroup essenceGroup)
    {
        var essenceButton = new Button
        {
            Icon = GD.Load<Texture2D>(essence.IconPath),
            ExpandIcon = true,
            ToggleMode = true,
            ButtonGroup = essenceGroup,
            FocusMode = FocusModeEnum.None,
            Alignment = HorizontalAlignment.Left,
            CustomMinimumSize = new Vector2(0f, EssenceIconSize.Y + 8f),
            TextureFilter = TextureFilterEnum.LinearWithMipmaps
        };
        essenceButton.AddThemeConstantOverride("icon_max_width", (int)EssenceIconSize.X);
        essenceButton.AddThemeColorOverride("font_color", Color.FromHtml(essence.ColorHex));
        essenceButton.Toggled += isPressed => SelectEssence(essence, isPressed);
        _essenceRows[essence] = (essenceButton, new Label());
        return essenceButton;
    }

    private Label CreateEssenceDetail(EssenceDefinition essence)
    {
        var detailLabel = _essenceRows[essence].Detail;
        detailLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        detailLabel.CustomMinimumSize = new Vector2(300f, 0f);
        detailLabel.AddThemeFontSizeOverride("font_size", 12);
        return detailLabel;
    }

    private Control CreatePreviewArea()
    {
        _previewLabel.BbcodeEnabled = true;
        _previewLabel.CustomMinimumSize = new Vector2(430f, 210f);
        _previewLabel.AddThemeFontSizeOverride("normal_font_size", 13);
        _comparisonRow.AddThemeConstantOverride("separation", 6);
        _comparisonRow.Alignment = BoxContainer.AlignmentMode.Center;
        _comparisonRow.AddChild(_beforeCard);
        _comparisonRow.AddChild(_afterCard);
        var previewArea = new VBoxContainer();
        previewArea.AddChild(_previewLabel);
        previewArea.AddChild(_comparisonRow);
        return previewArea;
    }

    private static Label CreateWarningLabel()
    {
        var warningLabel = new Label
        {
            Text = IrreversibleWarning,
            Modulate = WarningColor,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        warningLabel.AddThemeFontSizeOverride("font_size", 13);
        return warningLabel;
    }

    private Button CreateApplyButton()
    {
        _applyButton.Text = "Usar essência";
        _applyButton.FocusMode = FocusModeEnum.None;
        _applyButton.CustomMinimumSize = new Vector2(0f, 40f);
        _applyButton.AddThemeFontSizeOverride("font_size", 17);
        _applyButton.Pressed += ApplyEssence;
        return _applyButton;
    }

    private void SelectEssence(EssenceDefinition essence, bool isPressed)
    {
        if (!isPressed && _selectedEssence != essence)
        {
            return;
        }

        _selectedEssence = isPressed ? essence : null;
        _isShowingComparison = false;
        _statusLabel.Text = string.Empty;
        Refresh();
    }

    private void ApplyEssence()
    {
        if (_selectedItem is not { } originalItem || _selectedEssence is not { } essence)
        {
            return;
        }

        if (FindRejection(essence) is not null || _crafter.Apply(originalItem, essence) is not { } modifiedItem)
        {
            return;
        }

        var goldCost = CalculateCost(originalItem, essence);
        if (!_wallet.TryExchange(-goldCost))
        {
            _statusLabel.Text = PaymentFailure;
            return;
        }

        if (!_character.TryApplyEssence(originalItem, modifiedItem, essence.Id))
        {
            _wallet.TryExchange(goldCost);
            _statusLabel.Text = ApplyFailure;
            return;
        }

        _saveCharacter();
        ShowComparison(originalItem, modifiedItem, essence);
        ItemModified?.Invoke(modifiedItem);
    }

    private void ShowComparison(ItemInstance originalItem, ItemInstance modifiedItem, EssenceDefinition essence)
    {
        _selectedItem = modifiedItem;
        _isShowingComparison = true;
        var rarityColor = Color.FromHtml(_catalog.GetRarity(modifiedItem.RarityId).ColorHex);
        _beforeCard.Display("ANTES", _itemDescriber.Describe(originalItem, true), rarityColor);
        _afterCard.Display("DEPOIS", _itemDescriber.Describe(modifiedItem, true), rarityColor);
        Refresh();
        _statusLabel.Text = $"{essence.Name} usada.";
        ReservationsChanged?.Invoke();
    }

    private void HandleCharacterChange()
    {
        if (_selectedItem is not null && !_character.Inventory.Contains(_selectedItem))
        {
            _selectedItem = null;
            _isShowingComparison = false;
            ReservationsChanged?.Invoke();
        }

        Refresh();
    }

    private void Reset()
    {
        _selectedItem = null;
        _isShowingComparison = false;
        _statusLabel.Text = string.Empty;
        foreach (var (essenceButton, _) in _essenceRows.Values)
        {
            essenceButton.SetPressedNoSignal(false);
        }

        _selectedEssence = null;
        Refresh();
        ReservationsChanged?.Invoke();
    }

    private void DeselectRejectedEssence()
    {
        if (_selectedEssence is not { } essence || FindRejection(essence) is null)
        {
            return;
        }

        _essenceRows[essence].Button.SetPressedNoSignal(false);
        _selectedEssence = null;
    }

    private string? FindRejection(EssenceDefinition essence)
    {
        if (_character.Essences.Count(essence.Id) == 0)
        {
            return "Você não tem esta essência.";
        }

        if (_selectedItem is null)
        {
            return null;
        }

        if (_crafter.FindRejection(_selectedItem, essence) is { } rejection)
        {
            return rejection;
        }

        var goldCost = CalculateCost(_selectedItem, essence);
        return _wallet.Gold < goldCost ? $"Falta ouro: custa {goldCost:N0}." : null;
    }

    private long CalculateCost(ItemInstance item, EssenceDefinition essence)
    {
        return _catalog.Economy.CalculateEssenceCost(essence, item.ItemLevel);
    }

    private void Refresh()
    {
        if (!Visible)
        {
            return;
        }

        DeselectRejectedEssence();
        _selectedSlot.Display(_selectedItem, _catalog);
        foreach (var (essence, row) in _essenceRows)
        {
            RefreshEssenceRow(essence, row.Button, row.Detail);
        }

        _previewLabel.Visible = !_isShowingComparison;
        _comparisonRow.Visible = _isShowingComparison;
        _previewLabel.Text = DescribePreview();
        _applyButton.Disabled = !CanApply();
        _applyButton.Text = _selectedItem is { } item && _selectedEssence is { } essenceToUse
            ? $"Usar essência  ({CalculateCost(item, essenceToUse):N0} ouro)"
            : "Usar essência";
    }

    private bool CanApply()
    {
        return _selectedItem is not null && _selectedEssence is { } essence && FindRejection(essence) is null;
    }

    private void RefreshEssenceRow(EssenceDefinition essence, Button essenceButton, Label detailLabel)
    {
        var rejection = FindRejection(essence);
        essenceButton.Text = $"{essence.Name}  ×{_character.Essences.Count(essence.Id)}";
        essenceButton.Disabled = rejection is not null;
        essenceButton.TooltipText = rejection ?? essence.Description;
        detailLabel.Text = rejection ?? DescribeAvailableEssence(essence);
        detailLabel.Modulate = rejection is null ? DetailColor : RejectionColor;
    }

    private string DescribeAvailableEssence(EssenceDefinition essence)
    {
        return _selectedItem is null
            ? essence.Description
            : $"{essence.Description} Custa {CalculateCost(_selectedItem, essence):N0} ouro.";
    }

    private string DescribePreview()
    {
        if (_selectedItem is null)
        {
            return $"[color=#{MutedColorHex}]{ChooseItemText}[/color]";
        }

        if (_selectedEssence is null)
        {
            return $"[color=#{MutedColorHex}]{ChooseEssenceText}[/color]";
        }

        var goldCost = CalculateCost(_selectedItem, _selectedEssence);
        return _previewDescriber.Describe(_selectedItem, _selectedEssence, goldCost);
    }
}
