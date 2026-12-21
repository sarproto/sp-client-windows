using System.Windows;
using System.Windows.Media;

namespace TrustTunnel.App.Controls;

/// <summary>A lightweight, dependency-property driven traffic sparkline.</summary>
public sealed class Sparkline : FrameworkElement
{
    public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(
        nameof(Values), typeof(IList<double>), typeof(Sparkline),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnValuesChanged));

    public static readonly DependencyProperty LineBrushProperty = DependencyProperty.Register(
        nameof(LineBrush), typeof(Brush), typeof(Sparkline),
        new FrameworkPropertyMetadata(Brushes.DodgerBlue, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FillBrushProperty = DependencyProperty.Register(
        nameof(FillBrush), typeof(Brush), typeof(Sparkline),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(
        nameof(StrokeThickness), typeof(double), typeof(Sparkline),
        new FrameworkPropertyMetadata(1.8, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowGridProperty = DependencyProperty.Register(
        nameof(ShowGrid), typeof(bool), typeof(Sparkline),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty GridBrushProperty = DependencyProperty.Register(
        nameof(GridBrush), typeof(Brush), typeof(Sparkline),
        new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromArgb(20, 128, 150, 180)),
            FrameworkPropertyMetadataOptions.AffectsRender));

    public IList<double>? Values
    {
        get => (IList<double>?)GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    public Brush LineBrush
    {
        get => (Brush)GetValue(LineBrushProperty);
        set => SetValue(LineBrushProperty, value);
    }

    public Brush? FillBrush
    {
        get => (Brush?)GetValue(FillBrushProperty);
        set => SetValue(FillBrushProperty, value);
    }

    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    public bool ShowGrid
    {
        get => (bool)GetValue(ShowGridProperty);
        set => SetValue(ShowGridProperty, value);
    }

    public Brush GridBrush
    {
        get => (Brush)GetValue(GridBrushProperty);
        set => SetValue(GridBrushProperty, value);
    }

    private static void OnValuesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Sparkline sparkline) sparkline.InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 2 || height <= 2) return;

        if (ShowGrid)
        {
            var pen = new Pen(GridBrush, 1);
            for (var i = 1; i < 4; i++)
            {
                var y = height * i / 4.0;
                dc.DrawLine(pen, new Point(0, y), new Point(width, y));
            }
        }

        var values = Values;
        if (values == null || values.Count < 2) return;

        var max = 1.0;
        for (var i = 0; i < values.Count; i++)
        {
            var value = values[i];
            if (!double.IsFinite(value) || value <= 0) continue;
            if (value > max) max = value;
        }
        max *= 1.2;

        var points = new Point[values.Count];
        var step = width / Math.Max(1, values.Count - 1);
        for (var i = 0; i < values.Count; i++)
        {
            var value = values[i];
            if (!double.IsFinite(value) || value < 0) value = 0;
            var y = height - 2 - Math.Min(height - 4, value / max * (height - 4));
            points[i] = new Point(i * step, y);
        }

        if (FillBrush != null)
        {
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(new Point(0, height), true, true);
                context.LineTo(points[0], true, false);
                AppendSmoothLine(context, points);
                context.LineTo(new Point(width, height), true, false);
            }
            geometry.Freeze();
            dc.DrawGeometry(FillBrush, null, geometry);
        }

        var lineGeometry = new StreamGeometry();
        using (var context = lineGeometry.Open())
        {
            context.BeginFigure(points[0], false, false);
            AppendSmoothLine(context, points);
        }
        lineGeometry.Freeze();
        var linePen = new Pen(LineBrush, StrokeThickness)
        {
            LineJoin = PenLineJoin.Round,
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
        };
        dc.DrawGeometry(null, linePen, lineGeometry);
    }

    /// <summary>Draws a Catmull-Rom style curve through the points for a softer, modern graph.</summary>
    private static void AppendSmoothLine(StreamGeometryContext context, Point[] points)
    {
        for (var i = 1; i < points.Length; i++)
        {
            var p0 = i > 1 ? points[i - 2] : points[i - 1];
            var p1 = points[i - 1];
            var p2 = points[i];
            var p3 = i + 1 < points.Length ? points[i + 1] : p2;
            var c1 = new Point(p1.X + (p2.X - p0.X) / 6, p1.Y + (p2.Y - p0.Y) / 6);
            var c2 = new Point(p2.X - (p3.X - p1.X) / 6, p2.Y - (p3.Y - p1.Y) / 6);
            context.BezierTo(c1, c2, p2, true, false);
        }
    }
}
