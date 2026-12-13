using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class CurrencyStashView : VBoxContainer
{
    private const int SlotSpacing = 6;
    private const string FailureStatus = "Não foi possível salvar o baú. Nada mudou.";
    private const string FullStatus = "Você já carrega o máximo desta essência.";
    private const string UsageText = "Clique: tirar 1   •   Shift + clique: tirar tudo   •   Botão direito: quantidade\n"
        + "Para guardar, clique nas essências do inventário.\n"
        + "Só você vê. Vale para todos os seus personagens.";

    private static readonly Color GroupTitleColor = new(0.93f, 0.72f, 0.28f);
    private static readonly Color EmptyCellColor = new(0.1f, 0.09f, 0.13f, 0.7f);
    private static readonly Vector2 CellSize = new(56f, 56f);

    private readonly List<CurrencySlotButton> _slotButtons = [];
    private readonly Label _statusLabel = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly CurrencyAmountPrompt _amountPrompt = new();

    private Character _character = null!;
    private AccountCurrencyStash _currencyStash = null!;

    public void Initialize(Character character, GameCatalog catalog, AccountCurrencyStash currencyStash)
    {
        _character = character;
        _currencyStash = currencyStash;
        AddThemeConstantOverride("separation", 8);
        foreach (var group in catalog.StashCurrencyGroups)
        {
            AddGroup(group, catalog);
        }

        var usageLabel = new Label { Text = UsageText, Modulate = new Color(1f, 1f, 1f, 0.6f) };
        usageLabel.AddThemeFontSizeOverride("font_size", 12);
        _statusLabel.AddThemeFontSizeOverride("font_size", 13);
        _amountPrompt.Initialize();
        _amountPrompt.AmountConfirmed += (essence, amount) => Withdraw(essence, amount);
        AddChild(_amountPrompt);
        AddChild(usageLabel);
        AddChild(_statusLabel);
        currencyStash.Changed += Refresh;
    }

    public void Deposit(EssenceDefinition essence, bool isMovingAll)
    {
        var carriedCount = _character.Essences.Count(essence.Id);
        if (carriedCount == 0)
        {
            _statusLabel.Text = "Você não tem esta essência.";
            return;
        }

        ShowResult(_currencyStash.Deposit(_character, essence.Id, isMovingAll ? carriedCount : 1));
    }

    public void Refresh()
    {
        foreach (var slotButton in _slotButtons)
        {
            slotButton.Display(_currencyStash.Count(slotButton.Essence.Id));
        }
    }

    public void ClearStatus()
    {
        _statusLabel.Text = string.Empty;
        _amountPrompt.Close();
    }

    private void AddGroup(StashCurrencyGroup group, GameCatalog catalog)
    {
        var essencesByCell = catalog.StashCurrencySlots
            .Where(slot => slot.GroupId == group.Id)
            .Select(slot => (Slot: slot, Essence: FindEssence(slot, catalog)))
            .Where(entry => entry.Essence is not null)
            .ToDictionary(entry => (entry.Slot.Row, entry.Slot.Column), entry => entry.Essence!);
        if (essencesByCell.Count == 0)
        {
            return;
        }

        var titleLabel = new Label { Text = group.Name, Modulate = GroupTitleColor };
        titleLabel.AddThemeFontSizeOverride("font_size", 14);
        AddChild(titleLabel);
        AddChild(CreateGroupGrid(group, essencesByCell));
    }

    private GridContainer CreateGroupGrid(
        StashCurrencyGroup group,
        Dictionary<(int Row, int Column), EssenceDefinition> essencesByCell)
    {
        var grid = new GridContainer { Columns = group.Columns };
        grid.AddThemeConstantOverride("h_separation", SlotSpacing);
        grid.AddThemeConstantOverride("v_separation", SlotSpacing);
        for (var row = 0; row < group.Rows; row++)
        {
            for (var column = 0; column < group.Columns; column++)
            {
                grid.AddChild(essencesByCell.TryGetValue((row, column), out var essence)
                    ? CreateSlotButton(essence)
                    : CreateEmptyCell());
            }
        }

        return grid;
    }

    private static ColorRect CreateEmptyCell()
    {
        return new ColorRect
        {
            Color = EmptyCellColor,
            CustomMinimumSize = CellSize,
            MouseFilter = MouseFilterEnum.Ignore
        };
    }

    private static EssenceDefinition? FindEssence(StashCurrencySlot slot, GameCatalog catalog)
    {
        return slot.Kind == CurrencyKind.Essence ? catalog.FindEssence(slot.CurrencyId) : null;
    }

    private CurrencySlotButton CreateSlotButton(EssenceDefinition essence)
    {
        var slotButton = new CurrencySlotButton();
        slotButton.Initialize(essence);
        slotButton.WithdrawRequested += WithdrawFromClick;
        slotButton.AmountRequested += requestedEssence =>
            _amountPrompt.Open(requestedEssence, _currencyStash.Count(requestedEssence.Id));
        _slotButtons.Add(slotButton);
        return slotButton;
    }

    private void WithdrawFromClick(EssenceDefinition essence, bool isMovingAll)
    {
        var storedCount = _currencyStash.Count(essence.Id);
        Withdraw(essence, isMovingAll ? storedCount : 1);
    }

    private void Withdraw(EssenceDefinition essence, int amount)
    {
        if (_currencyStash.Count(essence.Id) == 0)
        {
            _statusLabel.Text = "O baú não tem esta essência.";
            return;
        }

        ShowResult(_currencyStash.Withdraw(_character, essence.Id, amount));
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
