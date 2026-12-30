using ArpgBase.Interface.Theming;
using Godot;

namespace ArpgBase.Interface;

public sealed class ActionBarPainter(IReadOnlyList<ActionSlot> slots)
{
    private const float SlotSize = ActionSlot.SlotSize;
    private const float IconMargin = 7f;
    private const float FrameWidth = 3f;
    private const int CaptionFontSize = 14;
    private const int OutlineSize = 5;

    private static readonly StyleBox SlotStyle = SlotStyles.Find(Colors.Transparent, false);
    private static readonly Color CooldownColor = new(0f, 0f, 0f, 0.68f);
    private static readonly Color UnavailableTint = new(0.35f, 0.35f, 0.4f);

    private readonly Dictionary<string, Texture2D> _icons = [];

    public void PaintBackgroundsAndPixelIcons(CanvasItem canvas)
    {
        foreach (var slot in slots)
        {
            canvas.DrawStyleBox(SlotStyle, FindSlotArea(slot));
        }

        PaintIcons(canvas, usesSmoothIcon: false);
    }

    public void PaintSmoothIcons(CanvasItem canvas)
    {
        PaintIcons(canvas, usesSmoothIcon: true);
    }

    public void PaintOverlays(CanvasItem canvas)
    {
        foreach (var slot in slots)
        {
            var slotArea = FindSlotArea(slot).Grow(-FrameWidth);
            var coveredHeight = slotArea.Size.Y * slot.State.CooldownRatio;
            canvas.DrawRect(new Rect2(slotArea.Position.X, slotArea.End.Y - coveredHeight, slotArea.Size.X, coveredHeight), CooldownColor);
        }

        foreach (var slot in slots)
        {
            var slotArea = FindSlotArea(slot);
            PaintCenteredText(canvas, slot.State.Caption, slotArea.Position + new Vector2(0f, SlotSize - 5f), CaptionFontSize);
            PaintCenteredText(
                canvas,
                slot.KeyName,
                slotArea.Position + new Vector2(0f, SlotSize + ActionSlot.KeyFontSize + 3f),
                ActionSlot.KeyFontSize);
        }
    }

    private void PaintIcons(CanvasItem canvas, bool usesSmoothIcon)
    {
        foreach (var slot in slots.Where(slot => slot.UsesSmoothIcon == usesSmoothIcon))
        {
            canvas.DrawTextureRect(
                LoadIcon(slot.State.IconPath),
                FindSlotArea(slot).Grow(-IconMargin),
                false,
                slot.State.IsAvailable ? Colors.White : UnavailableTint);
        }
    }

    private static void PaintCenteredText(CanvasItem canvas, string text, Vector2 position, int fontSize)
    {
        if (text.Length == 0)
        {
            return;
        }

        var font = InterfaceFonts.Text;
        canvas.DrawStringOutline(font, position, text, HorizontalAlignment.Center, SlotSize, fontSize, OutlineSize, Colors.Black);
        canvas.DrawString(font, position, text, HorizontalAlignment.Center, SlotSize, fontSize);
    }

    private static Rect2 FindSlotArea(ActionSlot slot)
    {
        return new Rect2(slot.Position, new Vector2(SlotSize, SlotSize));
    }

    private Texture2D LoadIcon(string iconPath)
    {
        if (_icons.TryGetValue(iconPath, out var icon))
        {
            return icon;
        }

        icon = GD.Load<Texture2D>(iconPath);
        _icons[iconPath] = icon;
        return icon;
    }
}
