using Godot;

namespace ArpgBase.Interface.Theming;

[Tool]
[GlobalClass]
public partial class CryptStyleBox : StyleBox
{
    private const float PixelsPerPoint = 3f;
    private const float PlaqueTolerance = 8f;

    [Export] public Texture2D? Frame { get; set; }
    [Export] public Texture2D? Body { get; set; }
    [Export] public Texture2D? Glow { get; set; }
    [Export] public Color FrameColor { get; set; } = Colors.White;
    [Export] public Color BodyColor { get; set; } = Colors.White;
    [Export] public Color GlowColor { get; set; } = Colors.White;
    [Export] public Vector2 Corner { get; set; } = new(30f, 30f);
    [Export] public float Overhang { get; set; }
    [Export] public float BodyInset { get; set; }
    [Export] public bool RepeatsEdges { get; set; }

    public override Rect2 _GetDrawRect(Rect2 rect) => rect.Grow(Overhang);

    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        var outerArea = rect.Grow(Overhang);
        if (Body is not null)
        {
            RenderingServer.CanvasItemAddTextureRect(
                toCanvasItem, outerArea.Grow(-BodyInset), Body.GetRid(), modulate: BodyColor);
        }

        DrawFrame(toCanvasItem, outerArea, Frame, FrameColor);
        DrawFrame(toCanvasItem, outerArea, Glow, GlowColor);
    }

    private void DrawFrame(Rid canvasItem, Rect2 area, Texture2D? texture, Color color)
    {
        if (texture is null || color.A <= 0f)
        {
            return;
        }

        var textureSize = texture.GetSize();
        var scale = FindScale(area.Size, textureSize);
        var corner = Corner * scale;
        float[] sourceColumns = [0f, Corner.X, textureSize.X - Corner.X, textureSize.X];
        float[] sourceRows = [0f, Corner.Y, textureSize.Y - Corner.Y, textureSize.Y];
        float[] columns = [area.Position.X, area.Position.X + corner.X, area.End.X - corner.X, area.End.X];
        float[] rows = [area.Position.Y, area.Position.Y + corner.Y, area.End.Y - corner.Y, area.End.Y];
        for (var part = 0; part < 9; part++)
        {
            var (row, column) = (part / 3, part % 3);
            if (RepeatsEdges && row == 1 && column == 1)
            {
                continue;
            }

            var source = Span(sourceColumns, sourceRows, column, row);
            var target = Span(columns, rows, column, row);
            DrawPart(canvasItem, texture, color, target, source, CountCopies(target, source, scale, column, row));
        }
    }

    private float FindScale(Vector2 areaSize, Vector2 textureSize)
    {
        var isPlaque = Corner.Y * 2f >= textureSize.Y - PlaqueTolerance;
        if (isPlaque)
        {
            return areaSize.Y / textureSize.Y;
        }

        var largestCorner = areaSize / (Corner * 2f);
        return Mathf.Min(1f / PixelsPerPoint, Mathf.Min(largestCorner.X, largestCorner.Y));
    }

    private static Rect2 Span(float[] columns, float[] rows, int column, int row)
    {
        return new Rect2(
            columns[column], rows[row], columns[column + 1] - columns[column], rows[row + 1] - rows[row]);
    }

    private Vector2I CountCopies(Rect2 target, Rect2 source, float scale, int column, int row)
    {
        return new Vector2I(
            RepeatsEdges && column == 1 ? CountCopies(target.Size.X, source.Size.X * scale) : 1,
            RepeatsEdges && row == 1 ? CountCopies(target.Size.Y, source.Size.Y * scale) : 1);
    }

    private static int CountCopies(float length, float copyLength)
    {
        return Mathf.Max(1, Mathf.RoundToInt(length / copyLength));
    }

    private static void DrawPart(
        Rid canvasItem, Texture2D texture, Color color, Rect2 target, Rect2 source, Vector2I copies)
    {
        if (target.Size.X <= 0.01f || target.Size.Y <= 0.01f)
        {
            return;
        }

        var copySize = target.Size / copies;
        for (var copy = 0; copy < copies.X * copies.Y; copy++)
        {
            var offset = new Vector2(copy % copies.X, copy / copies.X) * copySize;
            RenderingServer.CanvasItemAddTextureRectRegion(
                canvasItem, new Rect2(target.Position + offset, copySize), texture.GetRid(), source, color);
        }
    }
}
