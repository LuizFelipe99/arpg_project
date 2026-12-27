using ArpgBase.Accounts;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class MarketFilterPanel : VBoxContainer
{
    private const float LevelWidth = 40f;
    private const float PriceWidth = 70f;
    private const int LevelDigits = 3;
    private const int PriceDigits = 9;
    private const int SwatchSize = 12;
    private const int FontSize = 13;
    private const float MaximumChipHeight = 66f;

    private static readonly EquipmentSlot[] Slots = Enum.GetValues<EquipmentSlot>();
    private static (MarketOrder Order, string Name)[] Orders =>
    [
        (MarketOrder.Newest, Localize("Mais novos")),
        (MarketOrder.Cheapest, Localize("Menor preço")),
        (MarketOrder.MostExpensive, Localize("Maior preço")),
        (MarketOrder.HighestLevel, Localize("Maior nível"))
    ];

    private readonly MarketSuggestionField _searchField = new();
    private readonly HFlowContainer _chipFlow = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly ScrollContainer _chipArea = new()
    {
        Visible = false,
        HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
    };

    private readonly NumberField _minimumLevelField = new();
    private readonly NumberField _maximumLevelField = new();
    private readonly NumberField _minimumPriceField = new();
    private readonly NumberField _maximumPriceField = new();
    private readonly CurrencyOption _currencyOption = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly CheckBox _affordableBox = new() { FocusMode = FocusModeEnum.None };
    private readonly List<MarketFilterChip> _chips = [];

    private OptionButton _slotOption = null!;
    private OptionButton _rarityOption = null!;
    private OptionButton _classOption = null!;
    private OptionButton _orderOption = null!;
    private OptionButton _socketOption = null!;
    private MarketServices _services = null!;

    public event Action? Typed;
    public event Action? Chosen;

    public void Initialize(MarketServices services)
    {
        _services = services;
        AddThemeConstantOverride("separation", 6);
        _chipFlow.AddThemeConstantOverride("h_separation", 6);
        _chipFlow.AddThemeConstantOverride("v_separation", 4);
        _chipFlow.MinimumSizeChanged += FitChips;
        _chipArea.AddChild(_chipFlow);
        AddChild(CreateSearchRow());
        AddChild(_chipArea);
        AddChild(CreateKindRow());
        AddChild(CreateRangeRow());
    }

    public MarketSearch Describe(int pageIndex)
    {
        return new MarketSearch(
            _searchField.Text.Trim(),
            _slotOption.Selected > 0 ? Slots[_slotOption.Selected - 1] : null,
            _rarityOption.Selected > 0 ? _services.Catalog.Rarities[_rarityOption.Selected - 1].Id : null,
            Orders[Math.Max(0, _orderOption.Selected)].Order,
            pageIndex)
        {
            ClassId = _classOption.Selected > 0 ? _services.Catalog.Classes[_classOption.Selected - 1].Id : null,
            CurrencyId = _currencyOption.CurrencyId,
            MinimumLevel = _minimumLevelField.Number,
            MaximumLevel = _maximumLevelField.Number,
            MinimumPrice = _minimumPriceField.Number,
            MaximumPrice = _maximumPriceField.Number,
            MinimumSockets = Math.Max(0, _socketOption.Selected),
            BaseIds = _chips.Select(chip => chip.Suggestion.Base?.Id).OfType<string>().ToList(),
            Affixes = _chips.Select(chip => chip.Affix).OfType<AffixRequirement>().ToList(),
            Budget = _affordableBox.ButtonPressed ? MarketBudget.Describe(_services) : null
        };
    }

    private HBoxContainer CreateSearchRow()
    {
        _searchField.Initialize(new MarketCatalog(_services.Catalog));
        _searchField.TextChanged += _ => Typed?.Invoke();
        _searchField.SuggestionChosen += AddChip;
        _affordableBox.Text = Localize("Posso pagar");
        _affordableBox.TooltipText = Localize("Mostra só o que o seu ouro e os cristais da bolsa pagam.");
        _affordableBox.AddThemeFontSizeOverride("font_size", FontSize);
        _affordableBox.Pressed += Choose;
        return MarketControls.CreateRow(
            _searchField, _affordableBox, MarketControls.CreateButton(Localize("Limpar"), Clear));
    }

    private HBoxContainer CreateKindRow()
    {
        var catalog = _services.Catalog;
        _slotOption = MarketControls.CreateOption(
            Slots.Select(SlotNames.DescribeSingular).Prepend(Localize("Todos os tipos")), Choose);
        _rarityOption = MarketControls.CreateOption(
            catalog.Rarities.Select(rarity => rarity.Name).Prepend(Localize("Todas as raridades")), Choose);
        for (var rarityIndex = 0; rarityIndex < catalog.Rarities.Count; rarityIndex++)
        {
            _rarityOption.SetItemIcon(rarityIndex + 1, CreateSwatch(catalog.Rarities[rarityIndex].ColorHex));
        }

        _classOption = MarketControls.CreateOption(
            catalog.Classes.Select(characterClass => characterClass.Name).Prepend(Localize("Todas as classes")), Choose);
        _classOption.TooltipText = Localize("Mostra só o que a classe pode usar.");
        _orderOption = MarketControls.CreateOption(Orders.Select(order => order.Name), Choose);
        return MarketControls.CreateRow(_slotOption, _rarityOption, _classOption, _orderOption);
    }

    private HBoxContainer CreateRangeRow()
    {
        InitializeRange(_minimumLevelField, _maximumLevelField, LevelWidth, LevelDigits);
        InitializeRange(_minimumPriceField, _maximumPriceField, PriceWidth, PriceDigits);
        _currencyOption.Initialize(_services.Catalog, true);
        _currencyOption.CurrencyChosen += Choose;
        var maximumSockets = _services.Catalog.Rarities.Max(rarity => rarity.MaximumSockets);
        _socketOption = MarketControls.CreateOption(
            Enumerable.Range(1, maximumSockets)
                .Select(count => Localize($"{count}+ encaixes"))
                .Prepend(Localize("Encaixes")),
            Choose);
        return MarketControls.CreateRow(
            CreateLabel(Localize("Nível")),
            _minimumLevelField,
            _maximumLevelField,
            CreateLabel(Localize("Preço")),
            _minimumPriceField,
            _maximumPriceField,
            _currencyOption,
            _socketOption);
    }

    private void InitializeRange(NumberField minimumField, NumberField maximumField, float width, int digits)
    {
        minimumField.Initialize(Localize("mín."), width, digits);
        maximumField.Initialize(Localize("máx."), width, digits);
        minimumField.NumberChanged += () => Typed?.Invoke();
        maximumField.NumberChanged += () => Typed?.Invoke();
    }

    private static Label CreateLabel(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", FontSize);
        return label;
    }

    private static ImageTexture CreateSwatch(string colorHex)
    {
        var image = Image.CreateEmpty(SwatchSize, SwatchSize, false, Image.Format.Rgba8);
        image.Fill(Color.FromHtml(colorHex));
        return ImageTexture.CreateFromImage(image);
    }

    private void AddChip(MarketSuggestion suggestion)
    {
        if (_chips.Count < MarketRules.MaximumFilterCount && _chips.All(chip => chip.Suggestion != suggestion))
        {
            var chip = new MarketFilterChip();
            chip.Initialize(suggestion);
            chip.MinimumChanged += () => Typed?.Invoke();
            chip.Removed += RemoveChip;
            _chips.Add(chip);
            _chipFlow.AddChild(chip);
            _chipArea.Visible = true;
            if (suggestion.Stat is not null)
            {
                chip.AskMinimum();
            }
        }

        Choose();
    }

    private void FitChips()
    {
        var height = Math.Min(_chipFlow.GetCombinedMinimumSize().Y, MaximumChipHeight);
        _chipArea.CustomMinimumSize = new Vector2(0f, height);
    }

    private void RemoveChip(MarketFilterChip chip)
    {
        Discard(chip);
        Choose();
    }

    private void Discard(MarketFilterChip chip)
    {
        _chips.Remove(chip);
        chip.QueueFree();
        _chipArea.Visible = _chips.Count > 0;
    }

    private void Clear()
    {
        _chips.ToList().ForEach(Discard);
        foreach (var field in new LineEdit[]
                 {
                     _searchField, _minimumLevelField, _maximumLevelField, _minimumPriceField, _maximumPriceField
                 })
        {
            field.Clear();
        }

        foreach (var option in new[] { _slotOption, _rarityOption, _classOption, _socketOption, _currencyOption })
        {
            option.Select(0);
        }

        _affordableBox.ButtonPressed = false;
        Choose();
    }

    private void Choose() => Chosen?.Invoke();
}
