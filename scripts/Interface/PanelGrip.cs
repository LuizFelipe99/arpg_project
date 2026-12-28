using Godot;

namespace ArpgBase.Interface;

[Flags]
public enum PanelGrip
{
    None = 0,
    Left = 1,
    Right = 2,
    Top = 4,
    Bottom = 8,
    Move = 16
}

public static class PanelReshaper
{
    public const float EdgeWidth = 8f;

    public static PanelGrip FindGrip(Rect2 panel, Vector2 point, float headerHeight)
    {
        if (!panel.HasPoint(point))
        {
            return PanelGrip.None;
        }

        var grip = FindEdge(point.X - panel.Position.X, panel.End.X - point.X, PanelGrip.Left, PanelGrip.Right)
            | FindEdge(point.Y - panel.Position.Y, panel.End.Y - point.Y, PanelGrip.Top, PanelGrip.Bottom);
        if (grip != PanelGrip.None)
        {
            return grip;
        }

        return point.Y < panel.Position.Y + EdgeWidth + headerHeight ? PanelGrip.Move : PanelGrip.None;
    }

    public static Rect2 Reshape(Rect2 start, Vector2 motion, PanelGrip grip, Vector2 minimumSize, Vector2 area)
    {
        if (grip == PanelGrip.Move)
        {
            var farthestPosition = (area - start.Size).Max(Vector2.Zero);
            return new Rect2((start.Position + motion).Clamp(Vector2.Zero, farthestPosition), start.Size);
        }

        var left = start.Position.X;
        var top = start.Position.Y;
        var right = start.End.X;
        var bottom = start.End.Y;
        if (grip.HasFlag(PanelGrip.Left))
        {
            left = Mathf.Clamp(left + motion.X, 0f, Math.Max(0f, right - minimumSize.X));
        }

        if (grip.HasFlag(PanelGrip.Right))
        {
            right = Mathf.Clamp(right + motion.X, left + minimumSize.X, Math.Max(area.X, left + minimumSize.X));
        }

        if (grip.HasFlag(PanelGrip.Top))
        {
            top = Mathf.Clamp(top + motion.Y, 0f, Math.Max(0f, bottom - minimumSize.Y));
        }

        if (grip.HasFlag(PanelGrip.Bottom))
        {
            bottom = Mathf.Clamp(bottom + motion.Y, top + minimumSize.Y, Math.Max(area.Y, top + minimumSize.Y));
        }

        return new Rect2(left, top, right - left, bottom - top);
    }

    private static PanelGrip FindEdge(float distanceToStart, float distanceToEnd, PanelGrip start, PanelGrip end)
    {
        if (distanceToStart < EdgeWidth)
        {
            return start;
        }

        return distanceToEnd < EdgeWidth ? end : PanelGrip.None;
    }
}
