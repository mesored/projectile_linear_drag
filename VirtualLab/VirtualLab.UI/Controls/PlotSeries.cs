using Avalonia;
using Avalonia.Media;

namespace VirtualLab.UI.Controls;

/// <summary>Одна линия на графике: подпись, точки в единицах модели (м) и стиль.</summary>
/// <param name="Title">Подпись в легенде.</param>
/// <param name="Points">Точки (x, y) в метрах.</param>
/// <param name="Stroke">Цвет линии.</param>
/// <param name="Thickness">Толщина линии, пикселей.</param>
/// <param name="Dashed">Пунктирная линия.</param>
public sealed record PlotSeries(string Title, IReadOnlyList<Point> Points, IBrush Stroke, double Thickness = 2.0, bool Dashed = false);
