using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ArpgLauncher.App;

public sealed class StoneFrame : Decorator
{
    private const int CornerPixels = 286;
    private const double CornerSize = 80d;
    private const double BodyInset = 18d;

    public static readonly DependencyProperty FrameProperty = Register(nameof(Frame));
    public static readonly DependencyProperty BodyProperty = Register(nameof(Body));

    public BitmapSource? Frame
    {
        get => (BitmapSource?)GetValue(FrameProperty);
        set => SetValue(FrameProperty, value);
    }

    public BitmapSource? Body
    {
        get => (BitmapSource?)GetValue(BodyProperty);
        set => SetValue(BodyProperty, value);
    }

    protected override void OnRender(DrawingContext drawing)
    {
        var bodyArea = new Rect(RenderSize);
        bodyArea.Inflate(-BodyInset, -BodyInset);
        if (Body is not null)
        {
            drawing.DrawImage(Body, bodyArea);
        }

        if (Frame is not null)
        {
            DrawFrame(drawing, Frame);
        }
    }

    private static DependencyProperty Register(string name)
    {
        var metadata = new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender);
        return DependencyProperty.Register(name, typeof(BitmapSource), typeof(StoneFrame), metadata);
    }

    private void DrawFrame(DrawingContext drawing, BitmapSource frame)
    {
        int[] sourceColumns = [0, CornerPixels, frame.PixelWidth - CornerPixels, frame.PixelWidth];
        int[] sourceRows = [0, CornerPixels, frame.PixelHeight - CornerPixels, frame.PixelHeight];
        double[] columns = [0d, CornerSize, ActualWidth - CornerSize, ActualWidth];
        double[] rows = [0d, CornerSize, ActualHeight - CornerSize, ActualHeight];
        for (var part = 0; part < 9; part++)
        {
            var (row, column) = (part / 3, part % 3);
            if (row == 1 && column == 1)
            {
                continue;
            }

            var source = new Int32Rect(
                sourceColumns[column],
                sourceRows[row],
                sourceColumns[column + 1] - sourceColumns[column],
                sourceRows[row + 1] - sourceRows[row]);
            var target = new Rect(new Point(columns[column], rows[row]), new Point(columns[column + 1], rows[row + 1]));
            DrawRepeated(drawing, new CroppedBitmap(frame, source), target, row == 1);
        }
    }

    private static void DrawRepeated(DrawingContext drawing, BitmapSource piece, Rect target, bool isVerticalEdge)
    {
        const double Scale = CornerSize / CornerPixels;
        var copyCount = isVerticalEdge
            ? Math.Max(1, (int)Math.Round(target.Height / (piece.PixelHeight * Scale)))
            : 1;
        var copyHeight = target.Height / copyCount;
        for (var copy = 0; copy < copyCount; copy++)
        {
            var top = Math.Round(target.Top + (copy * copyHeight));
            var bottom = Math.Round(target.Top + ((copy + 1) * copyHeight));
            drawing.DrawImage(piece, new Rect(target.Left, top, target.Width, bottom - top));
        }
    }
}
