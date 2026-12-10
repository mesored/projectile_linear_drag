using Avalonia;

namespace VirtualLab.UI.Controls;

/// <summary>Преобразование метров модели в координаты графика.</summary>
internal readonly record struct PlotViewport(
    Rect Plot, double XMin, double XMax, double YMin, double YMax, double XStep, double YStep)
{
    public Point ToScreen(Point point) => new(
        Plot.Left + (point.X - XMin) / (XMax - XMin) * Plot.Width,
        Plot.Bottom - (point.Y - YMin) / (YMax - YMin) * Plot.Height);

    public static PlotViewport Create(
        Rect plot, double xMin, double xMax, double yMin, double yMax, bool equalAxisScale)
    {
        double xStep = NiceStep(xMax - xMin, 8);
        double yStep = NiceStep(yMax - yMin, 6);
        xMin = Math.Floor(xMin / xStep) * xStep;
        xMax = Math.Ceiling(xMax / xStep) * xStep;
        yMin = Math.Floor(yMin / yStep) * yStep;
        yMax = Math.Ceiling(yMax / yStep) * yStep;

        if (equalAxisScale)
        {
            // Расширяем меньший диапазон, чтобы метр по каждой оси занимал
            // одинаковое число пикселей. Уже рассчитанные точки не обрезаются.
            double metresPerPixel = Math.Max((xMax - xMin) / plot.Width, (yMax - yMin) / plot.Height);
            xMax = xMin + plot.Width * metresPerPixel;
            yMax = yMin + plot.Height * metresPerPixel;
            // Одинаковый шаг сетки делает клетки квадратными при любом размере окна.
            xStep = yStep = NiceStep(metresPerPixel * 80, 1);
        }

        return new PlotViewport(plot, xMin, xMax, yMin, yMax, xStep, yStep);
    }

    private static double NiceStep(double range, int targetTicks)
    {
        double raw = range / targetTicks;
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double normalized = raw / magnitude;
        double nice = normalized < 1.5 ? 1 : normalized < 3 ? 2 : normalized < 7 ? 5 : 10;
        return nice * magnitude;
    }
}
