using Godot;

namespace ArpgBase.Interface;

public sealed record ChatPlacement(float HorizontalRatio, float VerticalRatio, float Width, float Height)
{
    private const float LeftMargin = 12f;
    private const float BottomMargin = 78f;

    public static readonly Vector2 MinimumSize = new(290f, 120f);

    private static readonly Vector2 DefaultSize = new(304f, 190f);

    public static ChatPlacement Create(Rect2 panel, Vector2 area)
    {
        var freeSpace = area - panel.Size;
        return new ChatPlacement(
            FindRatio(panel.Position.X, freeSpace.X),
            FindRatio(panel.Position.Y, freeSpace.Y),
            panel.Size.X,
            panel.Size.Y);
    }

    public static Rect2 PlaceDefault(Vector2 area)
    {
        return new Rect2(new Vector2(LeftMargin, area.Y - BottomMargin - DefaultSize.Y), DefaultSize);
    }

    public static Rect2 PlaceAtTop(Vector2 topLeft)
    {
        return new Rect2(topLeft, DefaultSize);
    }

    public Rect2 Place(Vector2 area)
    {
        var size = new Vector2(Width, Height).Clamp(MinimumSize, area.Max(MinimumSize));
        var freeSpace = (area - size).Max(Vector2.Zero);
        var ratio = new Vector2(HorizontalRatio, VerticalRatio).Clamp(Vector2.Zero, Vector2.One);
        return new Rect2((freeSpace * ratio).Round(), size);
    }

    private static float FindRatio(float position, float freeSpace)
    {
        return freeSpace <= 0f ? 0f : Mathf.Clamp(position / freeSpace, 0f, 1f);
    }
}
