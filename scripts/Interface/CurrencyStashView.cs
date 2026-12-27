using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class CurrencyStashView : VBoxContainer
{
    private const int SlotSpacing = 4;
    private const float CellSize = 56f;
    private const float GemCellSize = 50f;
    private static string FailureStatus => Localize("Não foi possível salvar o baú. Nada mudou.");
    private static string FullStatus => Localize("Você já carrega o máximo desta moeda.");
    private static string WithdrawHint => Localize("Clique: tirar 1   •   Shift + clique: tirar tudo\nBotão direito: escolher a quantidade");
    private static string UsageText => Localize("Clique: tirar 1   •   Shift + clique: tirar tudo   •   Botão direito: quantidade\n"
        + "Para guardar, clique nas essências ou nas gemas da aba Cristais do inventário.\n"
        + "Só você vê. Vale para todos os seus personagens.");

    private readonly CurrencyBoard _board = new();
    private readonly Label _statusLabel = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly CurrencyAmountPrompt _amountPrompt = new();

    private Character _character = null!;
    private AccountCurrencyStash _currencyStash = null!;

    public void Initialize(Character character, GameCatalog catalog, AccountCurrencyStash currencyStash)
    {
        _character = character;
        _currencyStash = currencyStash;
        AddThemeConstantOverride("separation", 6);
        _board.Initialize(catalog, CellSize, GemCellSize, SlotSpacing);
        _board.PrimaryClicked += WithdrawFromClick;
        _board.SecondaryClicked += OpenAmountPrompt;
        AddChild(_board);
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
            _statusLabel.Text = Localize("Você não tem esta moeda.");
            return;
        }

        ShowResult(_currencyStash.Deposit(_character, currencyId, isMovingAll ? carriedCount : 1));
    }

    public void Refresh()
    {
        _board.Display(_currencyStash.Count, WithdrawHint);
    }

    public void ClearStatus()
    {
        _statusLabel.Text = string.Empty;
        _amountPrompt.Close();
    }

    private void OpenAmountPrompt(CurrencySlotButton slotButton)
    {
        _amountPrompt.Open(slotButton.Currency, _currencyStash.Count(slotButton.Currency.Id));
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
            _statusLabel.Text = Localize("O baú não tem esta moeda.");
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
