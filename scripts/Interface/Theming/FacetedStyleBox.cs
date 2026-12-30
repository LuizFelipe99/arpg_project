using Godot;

namespace ArpgBase.Interface.Theming;

[Tool]
[GlobalClass]
public partial class FacetedStyleBox : StyleBox
{
    private readonly StyleBoxFlat _frame = new() { DrawCenter = false, CornerDetail = 1 };

    [Export] public Color TopColor { get; set; } = Colors.White;
    [Export] public Color BottomColor { get; set; } = Colors.White;
    [Export] public Color BorderColor { get; set; } = Colors.White;
    [Export] public Color InlayColor { get; set; } = Colors.Transparent;
    [Export] public Color GlowColor { get; set; } = Colors.Transparent;
    [Export] public int BorderWidth { get; set; } = 1;
    [Export] public int CornerCut { get; set; } = 8;
    [Export] public int GlowSize { get; set; }
    [Export] public float InlayGap { get; set; } = 4f;

    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        var cut = FindCut(rect);
        DrawGlow(toCanvasItem, rect, cut);
        DrawFill(toCanvasItem, rect, cut);
        DrawOutline(toCanvasItem, rect, cut, BorderColor, BorderWidth);
        if (InlayColor.A <= 0f)
        {
            return;
        }

        var inlayRect = rect.Grow(-InlayGap);
        DrawOutline(toCanvasItem, inlayRect, Mathf.Max(0f, cut - InlayGap * 0.6f), InlayColor, 1);
    }

    public override Rect2 _GetDrawRect(Rect2 rect) => rect.Grow(GlowSize);

    private static Vector2[] CreateOutline(Rect2 rect, float cut)
    {
        var (start, end) = (rect.Position, rect.End);
        return
        [
            new Vector2(start.X + cut, start.Y),
            new Vector2(end.X - cut, start.Y),
            new Vector2(end.X, start.Y + cut),
            new Vector2(end.X, end.Y - cut),
            new Vector2(end.X - cut, end.Y),
            new Vector2(start.X + cut, end.Y),
            new Vector2(start.X, end.Y - cut),
            new Vector2(start.X, start.Y + cut)
        ];
    }

    private float FindCut(Rect2 rect) => Mathf.Min(CornerCut, Mathf.Min(rect.Size.X, rect.Size.Y) / 2f - 0.5f);

    private void DrawGlow(Rid toCanvasItem, Rect2 rect, float cut)
    {
        if (GlowSize == 0 || GlowColor.A <= 0f)
        {
            return;
        }

        _frame.SetCornerRadiusAll(Mathf.RoundToInt(cut));
        _frame.ShadowColor = GlowColor;
        _frame.ShadowSize = GlowSize;
        _frame.Draw(toCanvasItem, rect);
    }

    private void DrawFill(Rid toCanvasItem, Rect2 rect, float cut)
    {
        var points = CreateOutline(rect, cut);
        var colors = points
            .Select(point => TopColor.Lerp(BottomColor, (point.Y - rect.Position.Y) / rect.Size.Y))
            .ToArray();
        RenderingServer.CanvasItemAddPolygon(toCanvasItem, points, colors);
    }

    private static void DrawOutline(Rid toCanvasItem, Rect2 rect, float cut, Color color, int width)
    {
        var points = CreateOutline(rect.Grow(-width / 2f), cut);
        RenderingServer.CanvasItemAddPolyline(toCanvasItem, [.. points, points[0], points[1]], [color], width, true);
    }
}
