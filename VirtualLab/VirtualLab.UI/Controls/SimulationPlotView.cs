using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace VirtualLab.UI.Controls;

/// <summary>
/// График траекторий y(x) на Canvas-подобном элементе: сетка, оси с подписями,
/// несколько линий, легенда и маркер текущего положения тела для анимации.
/// Элемент только рисует готовые точки и ничего не рассчитывает.
/// </summary>
public sealed class SimulationPlotView : Control
{
    public static readonly StyledProperty<bool> EqualAxisScaleProperty =
        AvaloniaProperty.Register<SimulationPlotView, bool>(nameof(EqualAxisScale), defaultValue: true);

    static SimulationPlotView() => AffectsRender<SimulationPlotView>(EqualAxisScaleProperty);

    /// <summary>Один метр по X и Y имеет одинаковую длину на экране: углы не искажаются.</summary>
    public bool EqualAxisScale
    {
        get => GetValue(EqualAxisScaleProperty);
        set => SetValue(EqualAxisScaleProperty, value);
    }

    private const double MarginLeft = 64;
    private const double MarginRight = 20;
    private const double MarginTop = 20;
    private const double MarginBottom = 44;
    private const int MaxDrawnPoints = 2000;

    private static readonly IBrush BackgroundBrush = new ImmutableSolidColorBrush(Colors.White);
    private static readonly IBrush AxisBrush = new ImmutableSolidColorBrush(Color.FromRgb(60, 60, 60));
    private static readonly IBrush LegendBrush = new ImmutableSolidColorBrush(Colors.White, 0.9);
    private static readonly IBrush MarkerBrush = new ImmutableSolidColorBrush(Color.FromRgb(214, 39, 40));
    private static readonly IPen GridPen = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromRgb(228, 228, 228)), 1);
    private static readonly IPen AxisPen = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromRgb(60, 60, 60)), 1.2);
    private static readonly IPen GroundPen = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromRgb(140, 110, 70)), 2);
    private static readonly IPen MarkerOutline = new ImmutablePen(new ImmutableSolidColorBrush(Colors.White), 1.5);
    private static readonly Typeface LabelFont = Typeface.Default;

    private IReadOnlyList<PlotSeries> _series = Array.Empty<PlotSeries>();
    private Point? _marker;

    /// <summary>Заменяет линии графика и перерисовывает его.</summary>
    public void SetSeries(IReadOnlyList<PlotSeries> series)
    {
        _series = series ?? Array.Empty<PlotSeries>();
        _marker = null;
        InvalidateVisual();
    }

    /// <summary>Показывает маркер тела в точке (x, y), м.</summary>
    public void SetMarker(double x, double y)
    {
        _marker = new Point(x, y);
        InvalidateVisual();
    }

    /// <summary>Скрывает маркер.</summary>
    public void ClearMarker()
    {
        _marker = null;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        var size = Bounds.Size;
        context.FillRectangle(BackgroundBrush, new Rect(size));

        var plot = new Rect(
            MarginLeft,
            MarginTop,
            Math.Max(10, size.Width - MarginLeft - MarginRight),
            Math.Max(10, size.Height - MarginTop - MarginBottom));

        var (xMin, xMax, yMin, yMax) = GetDataRange();
        var viewport = PlotViewport.Create(plot, xMin, xMax, yMin, yMax, EqualAxisScale);
        (xMin, xMax, yMin, yMax) = (viewport.XMin, viewport.XMax, viewport.YMin, viewport.YMax);
        double xStep = viewport.XStep;
        double yStep = viewport.YStep;
        Point ToScreen(Point p) => viewport.ToScreen(p);

        DrawGridAndLabels(context, plot, xMin, xMax, xStep, yMin, yMax, yStep, ToScreen);

        using (context.PushClip(plot))
        {
            if (yMin <= 0 && yMax >= 0)
            {
                context.DrawLine(GroundPen, ToScreen(new Point(xMin, 0)), ToScreen(new Point(xMax, 0)));
            }

            foreach (var series in _series)
            {
                DrawSeries(context, series, ToScreen);
            }

            if (_marker is { } marker)
            {
                context.DrawEllipse(MarkerBrush, MarkerOutline, ToScreen(marker), 6, 6);
            }
        }

        context.DrawRectangle(null, AxisPen, plot);
        DrawText(context, "x, м", new Point(plot.Right - 28, plot.Bottom + 22), 12);
        DrawText(context, "y, м", new Point(6, plot.Top - 16), 12);

        if (_series.Count == 0)
        {
            DrawText(context, "Введите параметры и нажмите «Рассчитать»", new Point(plot.Left + 16, plot.Top + 16), 14);
        }
        else
        {
            DrawLegend(context, plot);
        }
    }

    private (double XMin, double XMax, double YMin, double YMax) GetDataRange()
    {
        double xMin = 0, xMax = 0, yMin = 0, yMax = 0;
        bool any = false;

        foreach (var series in _series)
        {
            foreach (var p in series.Points)
            {
                if (!double.IsFinite(p.X) || !double.IsFinite(p.Y))
                {
                    continue;
                }

                xMin = Math.Min(xMin, p.X);
                xMax = Math.Max(xMax, p.X);
                yMin = Math.Min(yMin, p.Y);
                yMax = Math.Max(yMax, p.Y);
                any = true;
            }
        }

        if (!any)
        {
            return (0, 10, 0, 5);
        }

        if (xMax - xMin < 1e-9)
        {
            xMax = xMin + 1;
        }

        if (yMax - yMin < 1e-9)
        {
            yMax = yMin + 1;
        }

        // Запас сверху и справа, чтобы линия не прилипала к рамке.
        yMax += (yMax - yMin) * 0.08;
        xMax += (xMax - xMin) * 0.03;
        return (xMin, xMax, yMin, yMax);
    }

    private static void DrawGridAndLabels(
        DrawingContext context, Rect plot,
        double xMin, double xMax, double xStep,
        double yMin, double yMax, double yStep,
        Func<Point, Point> toScreen)
    {
        for (double x = xMin; x <= xMax + xStep * 0.5; x += xStep)
        {
            var top = toScreen(new Point(x, yMax));
            var bottom = toScreen(new Point(x, yMin));
            context.DrawLine(GridPen, top, bottom);
            DrawText(context, FormatTick(x, xStep), new Point(bottom.X - 12, plot.Bottom + 4), 11);
        }

        for (double y = yMin; y <= yMax + yStep * 0.5; y += yStep)
        {
            var left = toScreen(new Point(xMin, y));
            var right = toScreen(new Point(xMax, y));
            context.DrawLine(GridPen, left, right);
            DrawText(context, FormatTick(y, yStep), new Point(6, left.Y - 8), 11);
        }
    }

    private static string FormatTick(double value, double step)
    {
        int decimals = step >= 1 ? 0 : (int)Math.Ceiling(-Math.Log10(step));
        if (Math.Abs(value) < step * 1e-6)
        {
            value = 0;
        }

        return value.ToString("F" + Math.Clamp(decimals, 0, 6), CultureInfo.CurrentCulture);
    }

    private static void DrawSeries(DrawingContext context, PlotSeries series, Func<Point, Point> toScreen)
    {
        if (series.Points.Count < 2)
        {
            return;
        }

        var pen = new Pen(series.Stroke, series.Thickness, series.Dashed ? DashStyle.Dash : null);
        int stride = Math.Max(1, series.Points.Count / MaxDrawnPoints);

        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            g.BeginFigure(toScreen(series.Points[0]), false);
            for (int i = stride; i < series.Points.Count; i += stride)
            {
                g.LineTo(toScreen(series.Points[i]));
            }

            // Последняя точка (приземление) рисуется всегда.
            g.LineTo(toScreen(series.Points[^1]));
            g.EndFigure(false);
        }

        context.DrawGeometry(null, pen, geometry);
    }

    private void DrawLegend(DrawingContext context, Rect plot)
    {
        const double rowHeight = 20;
        const double width = 250;
        double height = _series.Count * rowHeight + 8;
        var box = new Rect(plot.Right - width - 8, plot.Top + 8, width, height);

        context.FillRectangle(LegendBrush, box);
        context.DrawRectangle(null, GridPen, box);

        for (int i = 0; i < _series.Count; i++)
        {
            var series = _series[i];
            double y = box.Top + 4 + i * rowHeight + rowHeight / 2;
            var pen = new Pen(series.Stroke, series.Thickness, series.Dashed ? DashStyle.Dash : null);
            context.DrawLine(pen, new Point(box.Left + 8, y), new Point(box.Left + 36, y));
            DrawText(context, series.Title, new Point(box.Left + 44, y - 8), 12);
        }
    }

    private static void DrawText(DrawingContext context, string text, Point origin, double size)
    {
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            LabelFont,
            size,
            AxisBrush);
        context.DrawText(formatted, origin);
    }
}
