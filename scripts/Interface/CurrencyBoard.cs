using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class CurrencyBoard : VBoxContainer
{
    private const int GroupSpacing = 4;
    private const int TitleFontSize = 13;
    private const int WideGroupColumns = 8;

    private static readonly Color GroupTitleColor = InterfacePalette.Portal;
    private static readonly Color EmptyCellColor = InterfacePalette.Night with { A = 0.7f };

    private readonly List<CurrencySlotButton> _slotButtons = [];

    private float _cellSize;
    private float _wideGroupCellSize;
    private int _cellSpacing;

    public event Action<CurrencyDisplay, bool>? PrimaryClicked;
    public event Action<CurrencySlotButton>? SecondaryClicked;

    public void Initialize(GameCatalog catalog, float cellSize, float wideGroupCellSize, int cellSpacing)
    {
        _cellSize = cellSize;
        _wideGroupCellSize = wideGroupCellSize;
        _cellSpacing = cellSpacing;
        AddThemeConstantOverride("separation", GroupSpacing);
        foreach (var group in catalog.StashCurrencyGroups)
        {
            AddGroup(group, catalog);
        }
    }

    public void Display(Func<string, int> countCurrency, string actionHint)
    {
        foreach (var slotButton in _slotButtons)
        {
            slotButton.Display(countCurrency(slotButton.Currency.Id), actionHint);
        }
    }

    private void AddGroup(StashCurrencyGroup group, GameCatalog catalog)
    {
        var currenciesByCell = catalog.StashCurrencySlots
            .Where(slot => slot.GroupId == group.Id)
            .Select(slot => (Slot: slot, Currency: FindCurrency(slot, catalog)))
            .Where(entry => entry.Currency is not null)
            .ToDictionary(entry => (entry.Slot.Row, entry.Slot.Column), entry => entry.Currency!);
        if (currenciesByCell.Count == 0)
        {
            return;
        }

        var titleLabel = new Label
        {
            Text = group.Name, Modulate = GroupTitleColor, ThemeTypeVariation = "SectionTitle"
        };
        titleLabel.AddThemeFontSizeOverride("font_size", TitleFontSize);
        AddChild(titleLabel);
        AddChild(CreateGroupGrid(group, currenciesByCell));
    }

    private GridContainer CreateGroupGrid(
        StashCurrencyGroup group,
        Dictionary<(int Row, int Column), CurrencyDisplay> currenciesByCell)
    {
        var cellSize = Vector2.One * (group.Columns > WideGroupColumns ? _wideGroupCellSize : _cellSize);
        var grid = new GridContainer { Columns = group.Columns };
        grid.AddThemeConstantOverride("h_separation", _cellSpacing);
        grid.AddThemeConstantOverride("v_separation", _cellSpacing);
        for (var row = 0; row < group.Rows; row++)
        {
            for (var column = 0; column < group.Columns; column++)
            {
                grid.AddChild(currenciesByCell.TryGetValue((row, column), out var currency)
                    ? CreateSlotButton(currency, cellSize)
                    : CreateEmptyCell(cellSize));
            }
        }

        return grid;
    }

    private CurrencySlotButton CreateSlotButton(CurrencyDisplay currency, Vector2 cellSize)
    {
        var slotButton = new CurrencySlotButton();
        slotButton.Initialize(currency, cellSize);
        slotButton.PrimaryClicked += (clickedCurrency, isShiftPressed) =>
            PrimaryClicked?.Invoke(clickedCurrency, isShiftPressed);
        slotButton.SecondaryClicked += _ => SecondaryClicked?.Invoke(slotButton);
        _slotButtons.Add(slotButton);
        return slotButton;
    }

    private static ColorRect CreateEmptyCell(Vector2 cellSize)
    {
        return new ColorRect
        {
            Color = EmptyCellColor,
            CustomMinimumSize = cellSize,
            MouseFilter = MouseFilterEnum.Ignore
        };
    }

    private static CurrencyDisplay? FindCurrency(StashCurrencySlot slot, GameCatalog catalog)
    {
        return slot.Kind switch
        {
            CurrencyKind.Essence when catalog.FindEssence(slot.CurrencyId) is { } essence =>
                CurrencyDisplay.FromEssence(essence),
            CurrencyKind.Gem when catalog.FindGem(slot.CurrencyId) is { } gem => CurrencyDisplay.FromGem(gem),
            _ => null
        };
    }
}
