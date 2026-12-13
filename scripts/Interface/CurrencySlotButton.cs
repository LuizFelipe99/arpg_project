using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class CurrencySlotButton : Button
{
    private const float IconMargin = 7f;
    private const int CountFontSize = 13;

    private static readonly Vector2 SlotSize = new(56f, 56f);
    private static readonly Color EmptyTint = new(1f, 1f, 1f, 0.32f);
    private static readonly Color CountColor = new(1f, 0.95f, 0.8f);
    private static readonly Color CountOutlineColor = new(0f, 0f, 0f, 0.9f);

    private Texture2D _icon = null!;
    private int _count;

    public event Action<EssenceDefinition, bool>? WithdrawRequested;
    public event Action<EssenceDefinition>? AmountRequested;

    public EssenceDefinition Essence { get; private set; } = null!;

    public void Initialize(EssenceDefinition essence)
    {
        Essence = essence;
        _icon = GD.Load<Texture2D>(essence.IconPath);
        CustomMinimumSize = SlotSize;
        FocusMode = FocusModeEnum.None;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        GuiInput += HandleGuiInput;
    }

    public void Display(int count)
    {
        _count = count;
        TooltipText = $"{Essence.Name}  ×{count:N0}\n{Essence.Description}\n\n"
            + "Clique: tirar 1   •   Shift + clique: tirar tudo\nBotão direito: escolher a quantidade";
        QueueRedraw();
    }

    public override void _Draw()
    {
        var iconRect = new Rect2(Vector2.One * IconMargin, Size - Vector2.One * IconMargin * 2f);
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
            case MouseButton.Left:
                WithdrawRequested?.Invoke(Essence, mouseButton.ShiftPressed);
                return;
            case MouseButton.Right:
                AmountRequested?.Invoke(Essence);
                return;
        }
    }
}
