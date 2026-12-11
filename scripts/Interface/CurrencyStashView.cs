using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class CurrencyStashView : VBoxContainer
{
    private const int ColumnCount = 2;
    private const int IconWidth = 36;
    private const string FailureStatus = "Não foi possível salvar o baú. Nada mudou.";
    private const string FullStatus = "Você já carrega o máximo desta essência.";
    private const string UsageText = "Clique: tirar 1   •   Shift + clique: tirar tudo que couber\n"
        + "Para guardar, clique nas essências do inventário.\n"
        + "Só você vê. Vale para todos os seus personagens.";

    private static readonly Vector2 SlotSize = new(205f, 56f);

    private readonly Dictionary<EssenceDefinition, Button> _slotButtons = [];
    private readonly Label _statusLabel = new() { HorizontalAlignment = HorizontalAlignment.Center };

    private Character _character = null!;
    private AccountCurrencyStash _currencyStash = null!;

    public void Initialize(Character character, GameCatalog catalog, AccountCurrencyStash currencyStash)
    {
        _character = character;
        _currencyStash = currencyStash;
        AddThemeConstantOverride("separation", 8);
        var grid = new GridContainer { Columns = ColumnCount };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        var slotEssences = catalog.StashCurrencySlots
            .Select(slot => FindEssence(slot, catalog))
            .OfType<EssenceDefinition>();
        foreach (var essence in slotEssences)
        {
            grid.AddChild(CreateSlotButton(essence));
        }

        var usageLabel = new Label { Text = UsageText, Modulate = new Color(1f, 1f, 1f, 0.6f) };
        usageLabel.AddThemeFontSizeOverride("font_size", 12);
        _statusLabel.AddThemeFontSizeOverride("font_size", 13);
        AddChild(grid);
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
        foreach (var (essence, slotButton) in _slotButtons)
        {
            var count = _currencyStash.Count(essence.Id);
            slotButton.Text = $"{essence.Name}\n×{count:N0}";
            slotButton.Modulate = count == 0 ? new Color(1f, 1f, 1f, 0.45f) : Colors.White;
        }
    }

    public void ClearStatus()
    {
        _statusLabel.Text = string.Empty;
    }

    private static EssenceDefinition? FindEssence(StashCurrencySlot slot, GameCatalog catalog)
    {
        return slot.Kind == CurrencyKind.Essence ? catalog.FindEssence(slot.CurrencyId) : null;
    }

    private Button CreateSlotButton(EssenceDefinition essence)
    {
        var slotButton = new Button
        {
            Icon = GD.Load<Texture2D>(essence.IconPath),
            ExpandIcon = true,
            FocusMode = FocusModeEnum.None,
            Alignment = HorizontalAlignment.Left,
            CustomMinimumSize = SlotSize,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            TooltipText = essence.Description
        };
        slotButton.AddThemeConstantOverride("icon_max_width", IconWidth);
        slotButton.AddThemeColorOverride("font_color", Color.FromHtml(essence.ColorHex));
        slotButton.AddThemeFontSizeOverride("font_size", 14);
        slotButton.Pressed += () => Withdraw(essence, Input.IsKeyPressed(Key.Shift));
        _slotButtons[essence] = slotButton;
        return slotButton;
    }

    private void Withdraw(EssenceDefinition essence, bool isMovingAll)
    {
        var storedCount = _currencyStash.Count(essence.Id);
        if (storedCount == 0)
        {
            _statusLabel.Text = "O baú não tem esta essência.";
            return;
        }

        ShowResult(_currencyStash.Withdraw(_character, essence.Id, isMovingAll ? storedCount : 1));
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
