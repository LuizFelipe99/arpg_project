using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class ForgePanel : PanelContainer, IItemReceiver
{
    private const string InitialStatus = "Escolha 3 itens do mesmo tipo e da mesma raridade.";
    private const string DifferentRarityStatus = "Os 3 itens precisam ter a mesma raridade.";
    private const string DifferentTypeStatus = "Os 3 itens precisam ser do mesmo tipo: anel com anel, varinha com varinha.";
    private const string FullStatus = "A bancada já tem 3 itens.";

    private static readonly Vector2 IngredientSlotSize = new(64f, 64f);
    private static readonly Vector2 ResultSlotSize = new(84f, 84f);

    private readonly List<ItemInstance> _ingredients = [];
    private readonly List<ItemSlotButton> _ingredientButtons = [];
    private readonly Dictionary<RarityDefinition, Button> _fillButtons = [];
    private readonly ItemSlotButton _resultButton = new();

    [Export] private HBoxContainer _ingredientRow = null!;
    [Export] private CenterContainer _resultHolder = null!;
    [Export] private HBoxContainer _fillRow = null!;
    [Export] private Label _statusLabel = null!;
    [Export] private Button _forgeButton = null!;
    [Export] private Button _closeButton = null!;

    private Character _character = null!;
    private GameCatalog _catalog = null!;
    private ItemForge _itemForge = null!;
    private IActionRunner _actions = null!;
    private ItemInstance? _result;

    public event Action? ReservationsChanged;
    public event Action<ItemInstance>? ItemForged;

    public void Initialize(Character character, GameCatalog catalog, ItemForge itemForge, IActionRunner actions, ItemTooltip tooltip)
    {
        _actions = actions;
        _character = character;
        _catalog = catalog;
        _itemForge = itemForge;
        CreateSlots(tooltip);
        CreateFillButtons();
        _forgeButton.Pressed += Forge;
        _closeButton.Pressed += () => Visible = false;
        character.Changed += RemoveMissingIngredients;
        VisibilityChanged += Reset;
    }

    public bool IsReceiving => Visible;
    public string InventoryHint => "Clique: colocar ou tirar da bancada";

    public bool RefusesLockedItems => true;

    public bool Reserves(ItemInstance item) => _ingredients.Contains(item);

    public void AttachTabs(PanelTabs tabs)
    {
        var content = _forgeButton.GetParent();
        content.AddChild(tabs);
        content.MoveChild(tabs, 1);
    }

    public void Receive(ItemInstance item)
    {
        if (_ingredients.Remove(item))
        {
            UpdateIngredients();
            return;
        }

        if (FindRejection(item) is { } rejection)
        {
            _statusLabel.Text = rejection;
            return;
        }

        _ingredients.Add(item);
        UpdateIngredients();
    }

    private void CreateSlots(ItemTooltip tooltip)
    {
        for (var slotIndex = 0; slotIndex < ItemForge.IngredientCount; slotIndex++)
        {
            var ingredientButton = new ItemSlotButton();
            ingredientButton.Initialize(IngredientSlotSize);
            ingredientButton.PrimaryClicked += Receive;
            ingredientButton.Hovered += tooltip.Track;
            _ingredientButtons.Add(ingredientButton);
            _ingredientRow.AddChild(ingredientButton);
        }

        _resultButton.Initialize(ResultSlotSize);
        _resultButton.Hovered += tooltip.Track;
        _resultHolder.AddChild(_resultButton);
    }

    private void CreateFillButtons()
    {
        foreach (var rarity in _catalog.Rarities.Where(rarity => _itemForge.FindNextRarity(rarity.Id) is not null))
        {
            var fillButton = new Button
            {
                FocusMode = FocusModeEnum.None,
                SizeFlagsHorizontal = SizeFlags.ExpandFill
            };
            fillButton.AddThemeColorOverride("font_color", Color.FromHtml(rarity.ColorHex));
            fillButton.AddThemeFontSizeOverride("font_size", 13);
            fillButton.Pressed += () => Fill(rarity);
            _fillButtons[rarity] = fillButton;
            _fillRow.AddChild(fillButton);
        }
    }

    private string? FindRejection(ItemInstance item)
    {
        if (_itemForge.FindNextRarity(item.RarityId) is null)
        {
            return $"{_catalog.Rarities[^1].Name} já é a raridade máxima.";
        }

        if (_ingredients.Count == ItemForge.IngredientCount)
        {
            return FullStatus;
        }

        if (_ingredients.Count == 0)
        {
            return null;
        }

        if (!_itemForge.HasSameType(_ingredients[0], item))
        {
            return DifferentTypeStatus;
        }

        return _ingredients[0].RarityId == item.RarityId ? null : DifferentRarityStatus;
    }

    private void Fill(RarityDefinition rarity)
    {
        _ingredients.Clear();
        _ingredients.AddRange(_itemForge.FindForgeableGroups(_character.Inventory, rarity.Id)[0]);
        UpdateIngredients();
    }

    private async void Forge()
    {
        if (_actions.IsBusy)
        {
            return;
        }

        var outcome = await _actions.RunAsync(new ForgeItems(_ingredients.Select(ingredient => ingredient.Id).ToList()));
        if (outcome.Item is not { } forgedItem)
        {
            UpdateIngredients();
            _statusLabel.Text = outcome.FailureReason;
            return;
        }

        _ingredients.Clear();
        _result = forgedItem;
        var returnedGemCount = outcome.ReturnedGemCount;
        Refresh();
        _statusLabel.Text = $"Forjado: {_catalog.GetItem(forgedItem.DefinitionId).Name}"
            + $" ({_catalog.GetRarity(forgedItem.RarityId).Name})"
            + (returnedGemCount > 0 ? $". {returnedGemCount} gema(s) voltaram para a bolsa." : string.Empty);
        ItemForged?.Invoke(forgedItem);
    }

    private void RemoveMissingIngredients()
    {
        if (!Visible)
        {
            return;
        }

        _ingredients.RemoveAll(ingredient => !_character.Inventory.Contains(ingredient));
        Refresh();
    }

    private void Reset()
    {
        _ingredients.Clear();
        UpdateIngredients();
    }

    private void UpdateIngredients()
    {
        _result = null;
        Refresh();
        ReservationsChanged?.Invoke();
    }

    private void Refresh()
    {
        for (var slotIndex = 0; slotIndex < _ingredientButtons.Count; slotIndex++)
        {
            _ingredientButtons[slotIndex].Display(_ingredients.ElementAtOrDefault(slotIndex), _catalog);
        }

        foreach (var (rarity, fillButton) in _fillButtons)
        {
            fillButton.Text = $"3x {rarity.Name}";
            fillButton.Disabled = _itemForge.FindForgeableGroups(_character.Inventory, rarity.Id).Count == 0;
        }

        _forgeButton.Disabled = _ingredients.Count < ItemForge.IngredientCount;
        _resultButton.Display(_result, _catalog);
        _statusLabel.Text = DescribeIngredients();
        if (_result is not null)
        {
            return;
        }

        _resultButton.DisplayExpectedRarity(
            _ingredients.Count == 0 ? null : _itemForge.FindNextRarity(_ingredients[0].RarityId));
    }

    private string DescribeIngredients()
    {
        if (_ingredients.Count == 0)
        {
            return InitialStatus;
        }

        var typeName = ItemTypeNames.Describe(_catalog.GetItem(_ingredients[0].DefinitionId));
        var nextRarity = _itemForge.FindNextRarity(_ingredients[0].RarityId)!;
        if (_ingredients.Count < ItemForge.IngredientCount)
        {
            return $"{_ingredients.Count} de {ItemForge.IngredientCount} para criar: {typeName} {nextRarity.Name}.";
        }

        var possibleNames = _ingredients
            .Select(ingredient => _catalog.GetItem(ingredient.DefinitionId).Name)
            .Distinct();
        return $"Cria: {typeName} {nextRarity.Name}, nível {_itemForge.CalculateItemLevel(_ingredients)}\n"
            + string.Join(" ou ", possibleNames);
    }
}
