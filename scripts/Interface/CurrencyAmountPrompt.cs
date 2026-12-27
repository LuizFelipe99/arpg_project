using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class CurrencyAmountPrompt : HBoxContainer
{
    private readonly Label _nameLabel = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly SpinBox _amountBox = new() { MinValue = 1, Step = 1, CustomMinimumSize = new Vector2(90f, 0f) };

    private CurrencyDisplay? _currency;

    public event Action<CurrencyDisplay, int>? AmountConfirmed;

    public void Initialize()
    {
        AddThemeConstantOverride("separation", 6);
        _nameLabel.AddThemeFontSizeOverride("font_size", 13);
        var confirmButton = new Button { Text = Localize("Tirar"), FocusMode = FocusModeEnum.None };
        var cancelButton = new Button { Text = Localize("Cancelar"), FocusMode = FocusModeEnum.None };
        confirmButton.Pressed += Confirm;
        cancelButton.Pressed += Close;
        _amountBox.GetLineEdit().TextSubmitted += _ => Confirm();
        AddChild(_nameLabel);
        AddChild(_amountBox);
        AddChild(confirmButton);
        AddChild(cancelButton);
        Visible = false;
    }

    public void Open(CurrencyDisplay currency, int storedCount)
    {
        if (storedCount <= 0)
        {
            Close();
            return;
        }

        _currency = currency;
        _nameLabel.Text = Localize($"Tirar {currency.Name}");
        _amountBox.MaxValue = storedCount;
        _amountBox.Value = Math.Min(10, storedCount);
        Visible = true;
        _amountBox.GetLineEdit().GrabFocus();
    }

    public void Close()
    {
        _currency = null;
        Visible = false;
    }

    private void Confirm()
    {
        if (_currency is null)
        {
            return;
        }

        _amountBox.Apply();
        var currency = _currency;
        var amount = (int)_amountBox.Value;
        Close();
        AmountConfirmed?.Invoke(currency, amount);
    }
}
