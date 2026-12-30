using Godot;

namespace ArpgBase.Interface.Theming;

[Tool]
[GlobalClass]
public partial class GlossStyleBox : StyleBox
{
    private const float ShineShare = 0.42f;

    [Export] public Color Color { get; set; } = Colors.White;
    [Export] public float Inset { get; set; }

    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        var area = rect.Grow(-Inset);
        if (area.Size.X <= 0f || area.Size.Y <= 0f)
        {
            return;
        }

        var shineHeight = area.Size.Y * ShineShare;
        DrawBand(toCanvasItem, area with { Size = new Vector2(area.Size.X, shineHeight) }, Color.Lightened(0.3f), Color);
        DrawBand(
            toCanvasItem,
            new Rect2(area.Position + Vector2.Down * shineHeight, area.Size + Vector2.Up * shineHeight),
            Color,
            Color.Darkened(0.55f));
    }

    private static void DrawBand(Rid canvasItem, Rect2 area, Color top, Color bottom)
    {
        Vector2[] corners =
            [area.Position, new(area.End.X, area.Position.Y), area.End, new(area.Position.X, area.End.Y)];
        RenderingServer.CanvasItemAddPolygon(canvasItem, corners, [top, top, bottom, bottom]);
    }
}
