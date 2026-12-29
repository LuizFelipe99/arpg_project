using System.Windows;
using System.Windows.Media;

namespace ArpgLauncher.App;

public sealed class ProgressArc : FrameworkElement
{
    private const int SegmentCount = 80;
    private const double SweepDegrees = 268d;
    private const double GapShare = 0.28d;

    public static readonly DependencyProperty PercentageProperty = Register(nameof(Percentage), 0d);
    public static readonly DependencyProperty ThicknessProperty = Register(nameof(Thickness), 6d);
    public static readonly DependencyProperty FillProperty = Register<Brush>(nameof(Fill), Brushes.White);
    public static readonly DependencyProperty TrackProperty = Register<Brush>(nameof(Track), Brushes.Gray);

    public double Percentage
    {
        get => (double)GetValue(PercentageProperty);
        set => SetValue(PercentageProperty, value);
    }

    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    public Brush Fill
    {
        get => (Brush)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public Brush Track
    {
        get => (Brush)GetValue(TrackProperty);
        set => SetValue(TrackProperty, value);
    }

    protected override void OnRender(DrawingContext drawing)
    {
        var filledSegments = (int)Math.Round(SegmentCount * Percentage / 100d);
        var fillPen = new Pen(Fill, Thickness);
        var trackPen = new Pen(Track, Thickness);
        for (var segment = 0; segment < SegmentCount; segment++)
        {
            drawing.DrawGeometry(null, segment < filledSegments ? fillPen : trackPen, CreateSegment(segment));
        }
    }

    private static DependencyProperty Register<TValue>(string name, TValue defaultValue)
    {
        var metadata = new FrameworkPropertyMetadata(defaultValue, FrameworkPropertyMetadataOptions.AffectsRender);
        return DependencyProperty.Register(name, typeof(TValue), typeof(ProgressArc), metadata);
    }

    private StreamGeometry CreateSegment(int segment)
    {
        const double SegmentDegrees = SweepDegrees / SegmentCount;
        var startDegrees = (segment * SegmentDegrees) - (SweepDegrees / 2d);
        var endDegrees = startDegrees + (SegmentDegrees * (1d - GapShare));
        var radius = (Math.Min(ActualWidth, ActualHeight) - Thickness) / 2d;
        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        {
            path.BeginFigure(FindPoint(startDegrees, radius), false, false);
            path.ArcTo(
                FindPoint(endDegrees, radius), new Size(radius, radius), 0d, false, SweepDirection.Clockwise, true, false);
        }

        geometry.Freeze();
        return geometry;
    }

    private Point FindPoint(double degreesFromTop, double radius)
    {
        var angle = degreesFromTop * Math.PI / 180d;
        return new Point(
            (ActualWidth / 2d) + (radius * Math.Sin(angle)),
            (ActualHeight / 2d) - (radius * Math.Cos(angle)));
    }
}
