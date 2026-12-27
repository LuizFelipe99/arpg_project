using Godot;

namespace ArpgBase.Interface;

public partial class NumberField : LineEdit
{
    private const int FontSize = 13;

    public event Action? NumberChanged;

    public long? Number => long.TryParse(Text, out var number) ? number : null;

    public void Initialize(string placeholder, float width, int maximumDigits, string tooltip = "")
    {
        PlaceholderText = placeholder;
        CustomMinimumSize = new Vector2(width, 0f);
        MaxLength = maximumDigits;
        TooltipText = tooltip;
        SelectAllOnFocus = true;
        AddThemeFontSizeOverride("font_size", FontSize);
        TextChanged += KeepDigits;
    }

    private void KeepDigits(string typedText)
    {
        var digits = string.Concat(typedText.Where(char.IsAsciiDigit));
        if (digits != typedText)
        {
            var caret = CaretColumn - (typedText.Length - digits.Length);
            Text = digits;
            CaretColumn = Math.Max(0, caret);
        }

        NumberChanged?.Invoke();
    }
}
