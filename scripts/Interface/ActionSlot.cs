using Godot;

namespace ArpgBase.Interface;

public readonly record struct ActionSlotState(string IconPath, float CooldownRatio, bool IsAvailable, string Caption);

public partial class ActionSlot : Control
{
    private const float SlotSize = 48f;
    private const float IconMargin = 7f;
    private const int KeyFontSize = 11;
    private const int CaptionFontSize = 14;

    private static readonly Color BackgroundColor = new(0.07f, 0.06f, 0.1f, 0.92f);
    private static readonly Color BorderColor = new(0.42f, 0.37f, 0.52f);
    private static readonly Color CooldownColor = new(0f, 0f, 0f, 0.68f);
    private static readonly Color UnavailableTint = new(0.35f, 0.35f, 0.4f);

    private string _keyName = string.Empty;
    private Func<ActionSlotState> _readState = null!;
    private bool _isPointerInside;

    public event Action? PointerEntered;
    public event Action? PointerLeft;

    public void Initialize(string keyName, Func<ActionSlotState> readState)
    {
        _keyName = keyName;
        _readState = readState;
        CustomMinimumSize = new Vector2(SlotSize, SlotSize + KeyFontSize + 6f);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Process(double delta)
    {
        QueueRedraw();
        TrackPointer();
    }

    public override void _Draw()
    {
        var state = _readState();
        var slotArea = new Rect2(0f, 0f, SlotSize, SlotSize);
        DrawRect(slotArea, BackgroundColor);
        DrawTextureRect(
            GD.Load<Texture2D>(state.IconPath),
            slotArea.Grow(-IconMargin),
            false,
            state.IsAvailable ? Colors.White : UnavailableTint);
        var coveredHeight = SlotSize * state.CooldownRatio;
        DrawRect(new Rect2(0f, SlotSize - coveredHeight, SlotSize, coveredHeight), CooldownColor);
        DrawRect(slotArea, BorderColor, false, 2f);
        DrawCenteredText(state.Caption, SlotSize - 5f, CaptionFontSize);
        DrawCenteredText(_keyName, SlotSize + KeyFontSize + 3f, KeyFontSize);
    }

    private void TrackPointer()
    {
        var isPointerInside = GetGlobalRect().HasPoint(GetGlobalMousePosition())
            && GetViewport().GuiGetHoveredControl() is null;
        if (isPointerInside == _isPointerInside)
        {
            return;
        }

        _isPointerInside = isPointerInside;
        (isPointerInside ? PointerEntered : PointerLeft)?.Invoke();
    }

    private void DrawCenteredText(string text, float baseline, int fontSize)
    {
        var font = ThemeDB.FallbackFont;
        var textPosition = new Vector2(0f, baseline);
        DrawStringOutline(font, textPosition, text, HorizontalAlignment.Center, SlotSize, fontSize, 5, Colors.Black);
        DrawString(font, textPosition, text, HorizontalAlignment.Center, SlotSize, fontSize);
    }
}
