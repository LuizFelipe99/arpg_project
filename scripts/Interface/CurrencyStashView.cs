using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class CurrencyStashView : VBoxContainer
{
    private const int SlotSpacing = 4;
    private const int WideGroupColumns = 8;
    private const string FailureStatus = "Não foi possível salvar o baú. Nada mudou.";
    private const string FullStatus = "Você já carrega o máximo desta moeda.";
    private const string UsageText = "Clique: tirar 1   •   Shift + clique: tirar tudo   •   Botão direito: quantidade\n"
        + "Para guardar, clique nas essências ou nas gemas do inventário.\n"
        + "Só você vê. Vale para todos os seus personagens.";

    private static readonly Color GroupTitleColor = new(0.93f, 0.72f, 0.28f);
    private static readonly Color EmptyCellColor = new(0.1f, 0.09f, 0.13f, 0.7f);
    private static readonly Vector2 NormalCellSize = new(56f, 56f);
    private static readonly Vector2 CompactCellSize = new(50f, 50f);

    private readonly List<CurrencySlotButton> _slotButtons = [];
    private readonly Label _statusLabel = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly CurrencyAmountPrompt _amountPrompt = new();

    private Character _character = null!;
    private AccountCurrencyStash _currencyStash = null!;

    public void Initialize(Character character, GameCatalog catalog, AccountCurrencyStash currencyStash)
    {
        _character = character;
        _currencyStash = currencyStash;
        AddThemeConstantOverride("separation", 6);
        foreach (var group in catalog.StashCurrencyGroups)
        {
            AddGroup(group, catalog);
        }

        var usageLabel = new Label { Text = UsageText, Modulate = new Color(1f, 1f, 1f, 0.6f) };
        usageLabel.AddThemeFontSizeOverride("font_size", 11);
        _statusLabel.AddThemeFontSizeOverride("font_size", 13);
        _amountPrompt.Initialize();
        _amountPrompt.AmountConfirmed += (currency, amount) => Withdraw(currency, amount);
        AddChild(_amountPrompt);
        AddChild(usageLabel);
        AddChild(_statusLabel);
        currencyStash.Changed += Refresh;
    }

    public void Deposit(string currencyId, bool isMovingAll)
    {
        var carriedCount = _character.FindCurrencyPouch(currencyId).Count(currencyId);
        if (carriedCount == 0)
        {
            _statusLabel.Text = "Você não tem esta moeda.";
            return;
        }

        ShowResult(_currencyStash.Deposit(_character, currencyId, isMovingAll ? carriedCount : 1));
    }

    public void DepositAllGems()
    {
        var carriedGems = _character.Gems.Counts.ToList();
        if (carriedGems.Count == 0)
        {
            _statusLabel.Text = "Você não tem gemas.";
            return;
        }

        foreach (var (gemId, count) in carriedGems)
        {
            var result = _currencyStash.Deposit(_character, gemId, count);
            if (result != StashTransferResult.Completed)
            {
                ShowResult(result);
                return;
            }
        }

        _statusLabel.Text = "Gemas guardadas.";
    }

    public void Refresh()
    {
        foreach (var slotButton in _slotButtons)
        {
            slotButton.Display(_currencyStash.Count(slotButton.Currency.Id));
        }
    }

    public void ClearStatus()
    {
        _statusLabel.Text = string.Empty;
        _amountPrompt.Close();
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

        var titleLabel = new Label { Text = group.Name, Modulate = GroupTitleColor };
        titleLabel.AddThemeFontSizeOverride("font_size", 13);
        AddChild(titleLabel);
        AddChild(CreateGroupGrid(group, currenciesByCell));
    }

    private GridContainer CreateGroupGrid(
        StashCurrencyGroup group,
        Dictionary<(int Row, int Column), CurrencyDisplay> currenciesByCell)
    {
        var cellSize = group.Columns > WideGroupColumns ? CompactCellSize : NormalCellSize;
        var grid = new GridContainer { Columns = group.Columns };
        grid.AddThemeConstantOverride("h_separation", SlotSpacing);
        grid.AddThemeConstantOverride("v_separation", SlotSpacing);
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
                new CurrencyDisplay(essence.Id, essence.Name, essence.Description, essence.IconPath),
            CurrencyKind.Gem when catalog.FindGem(slot.CurrencyId) is { } gem =>
                new CurrencyDisplay(gem.Id, gem.Name, StatFormatter.GetLabel(gem.Type.Stat), gem.IconPath),
            _ => null
        };
    }

    private CurrencySlotButton CreateSlotButton(CurrencyDisplay currency, Vector2 cellSize)
    {
        var slotButton = new CurrencySlotButton();
        slotButton.Initialize(currency, cellSize);
        slotButton.WithdrawRequested += WithdrawFromClick;
        slotButton.AmountRequested += requestedCurrency =>
            _amountPrompt.Open(requestedCurrency, _currencyStash.Count(requestedCurrency.Id));
        _slotButtons.Add(slotButton);
        return slotButton;
    }

    private void WithdrawFromClick(CurrencyDisplay currency, bool isMovingAll)
    {
        var storedCount = _currencyStash.Count(currency.Id);
        Withdraw(currency, isMovingAll ? storedCount : 1);
    }

    private void Withdraw(CurrencyDisplay currency, int amount)
    {
        if (_currencyStash.Count(currency.Id) == 0)
        {
            _statusLabel.Text = "O baú não tem esta moeda.";
            return;
        }

        ShowResult(_currencyStash.Withdraw(_character, currency.Id, amount));
    }

    private void ShowResult(StashTransferResult result)
    {
        _statusLabel.Text = result switch
        {
            StashTransferResult.Completed => string.Empty,
            StashTransferResult.DestinationFull => FullStatus,
            _ => FailureStatus
        };
    }
}
