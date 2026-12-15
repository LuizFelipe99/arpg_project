using Godot;

namespace ArpgBase.Interface;

public partial class PotionSlotButton : Button
{
    private const float IconMargin = 9f;
    private const int KeyFontSize = 13;
    private const int CountFontSize = 12;
    private const int OutlineSize = 4;

    private static readonly Color KeyColor = new(1f, 0.85f, 0.45f);
    private static readonly Color CountColor = new(1f, 0.95f, 0.8f);
    private static readonly Color OutlineColor = new(0f, 0f, 0f, 0.9f);
    private static readonly Color EmptyTint = new(1f, 1f, 1f, 0.3f);

    private string _keyName = string.Empty;
    private Texture2D? _icon;
    private string _countText = string.Empty;
    private bool _isDepleted;

    public void Initialize(string keyName, Vector2 slotSize)
    {
        _keyName = keyName;
        CustomMinimumSize = slotSize;
        FocusMode = FocusModeEnum.None;
        TextureFilter = TextureFilterEnum.Nearest;
    }

    public void Display(Texture2D? icon, string countText, bool isDepleted, string tooltip)
    {
        _icon = icon;
        _countText = countText;
        _isDepleted = isDepleted;
        TooltipText = tooltip;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_icon is not null)
        {
            var iconRect = new Rect2(Vector2.One * IconMargin, Size - Vector2.One * IconMargin * 2f);
            DrawTextureRect(_icon, iconRect, false, _isDepleted ? EmptyTint : Colors.White);
        }

        var font = GetThemeDefaultFont();
        DrawOutlinedText(font, new Vector2(5f, KeyFontSize + 2f), _keyName, KeyFontSize, KeyColor);
        if (_countText.Length == 0)
        {
            return;
        }

        var countWidth = font.GetStringSize(_countText, HorizontalAlignment.Left, -1, CountFontSize).X;
        DrawOutlinedText(font, new Vector2(Size.X - countWidth - 5f, Size.Y - 5f), _countText, CountFontSize, CountColor);
    }

    private void DrawOutlinedText(Font font, Vector2 baseline, string text, int fontSize, Color color)
    {
        DrawStringOutline(font, baseline, text, HorizontalAlignment.Left, -1, fontSize, OutlineSize, OutlineColor);
        DrawString(font, baseline, text, HorizontalAlignment.Left, -1, fontSize, color);
    }
}
