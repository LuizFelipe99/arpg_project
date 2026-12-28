using ArpgBase.Items;
using ArpgBase.Mobile;
using Godot;

namespace ArpgBase.Interface;

public partial class CurrencySlotButton : Button
{
    private const float IconMarginRatio = 0.13f;
    private const int CountFontSize = 13;

    private static readonly Color EmptyTint = new(1f, 1f, 1f, 0.32f);
    private static readonly Color CountColor = new(1f, 0.95f, 0.8f);
    private static readonly Color CountOutlineColor = new(0f, 0f, 0f, 0.9f);
    private static readonly Color HeldBorderColor = new(1f, 0.82f, 0.35f);
    private const float HeldBorderWidth = 2f;

    private Texture2D _icon = null!;
    private int _count;
    private bool _isHeld;

    public event Action<CurrencyDisplay, bool>? PrimaryClicked;
    public event Action<CurrencyDisplay>? SecondaryClicked;

    public CurrencyDisplay Currency { get; private set; } = null!;
    public Texture2D CurrencyIcon => _icon;

    public void Initialize(CurrencyDisplay currency, Vector2 slotSize)
    {
        Currency = currency;
        _icon = GD.Load<Texture2D>(currency.IconPath);
        CustomMinimumSize = slotSize;
        FocusMode = FocusModeEnum.None;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        GuiInput += HandleGuiInput;
    }

    public void Display(int count, string actionHint)
    {
        _count = count;
        TooltipText = actionHint.Length == 0
            ? $"{Currency.Name}  ×{count:N0}\n{Currency.Description}"
            : $"{Currency.Name}  ×{count:N0}\n{Currency.Description}\n\n{actionHint}";
        QueueRedraw();
    }

    public void DisplayHeld(bool isHeld)
    {
        if (_isHeld == isHeld)
        {
            return;
        }

        _isHeld = isHeld;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_isHeld)
        {
            DrawRect(new Rect2(Vector2.Zero, Size), HeldBorderColor, false, HeldBorderWidth);
        }

        var iconMargin = Size * IconMarginRatio;
        var iconRect = new Rect2(iconMargin, Size - iconMargin * 2f);
        DrawTextureRect(_icon, iconRect, false, _count == 0 ? EmptyTint : Colors.White);
        if (_count == 0)
        {
            return;
        }

        DrawCount();
    }

    private void DrawCount()
    {
        var font = GetThemeDefaultFont();
        var countText = _count.ToString("N0");
        var textWidth = font.GetStringSize(countText, HorizontalAlignment.Left, -1, CountFontSize).X;
        var baseline = new Vector2(Size.X - textWidth - 4f, Size.Y - 5f);
        DrawStringOutline(font, baseline, countText, HorizontalAlignment.Left, -1, CountFontSize, 4, CountOutlineColor);
        DrawString(font, baseline, countText, HorizontalAlignment.Left, -1, CountFontSize, CountColor);
    }

    private void HandleGuiInput(InputEvent inputEvent)
    {
        if (inputEvent is not InputEventMouseButton { Pressed: true } mouseButton)
        {
            return;
        }

        switch (mouseButton.ButtonIndex)
        {
            case MouseButton.Left when MobilePlatform.IsActive:
                SecondaryClicked?.Invoke(Currency);
                return;
            case MouseButton.Left:
                PrimaryClicked?.Invoke(Currency, mouseButton.ShiftPressed);
                return;
            case MouseButton.Right:
                SecondaryClicked?.Invoke(Currency);
                return;
        }
    }
}
