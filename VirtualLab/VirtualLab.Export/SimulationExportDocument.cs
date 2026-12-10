using VirtualLab.Core.Models;

namespace VirtualLab.Export;

// Контракт файла отделён от Core: добавление вычисляемого свойства в модель
// не должно незаметно менять схему экспорта (например, Tau = Infinity при k = 0).
internal sealed record SimulationExportDocument(
    int SchemaVersion,
    string SolverName,
    ExportParameters Parameters,
    ExportSummary Summary,
    IReadOnlyList<ExportPoint> Points,
    IReadOnlyList<ExportPoint> ExactPoints)
{
    public static SimulationExportDocument Create(SimulationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(result.Parameters);
        ArgumentNullException.ThrowIfNull(result.Points);
        ArgumentNullException.ThrowIfNull(result.ExactPoints);

        if (result.Points.Count == 0 || result.Points.Count != result.ExactPoints.Count)
        {
            throw new ArgumentException("Численная и точная траектории должны содержать одинаковое ненулевое число точек.", nameof(result));
        }

        var p = result.Parameters;
        if (p.Validate().Count > 0 || (p.DragCoefficient > 0 && (!double.IsFinite(p.Tau) || p.Tau <= 0)))
        {
            throw new ArgumentException("Параметры результата непригодны для экспорта.", nameof(result));
        }

        RequireFinite(result.FlightTime, result.Range, result.MaxHeight, result.MaxPositionError);

        var points = new ExportPoint[result.Points.Count];
        var exactPoints = new ExportPoint[result.Points.Count];
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = ExportPoint.From(result.Points[i]);
            exactPoints[i] = ExportPoint.From(result.ExactPoints[i]);
            if (points[i].Time != exactPoints[i].Time)
            {
                throw new ArgumentException("Моменты времени численной и точной траекторий должны совпадать.", nameof(result));
            }
        }

        return new SimulationExportDocument(
            1, result.SolverName,
            new ExportParameters(p.Mass, p.DragCoefficient, p.InitialSpeed, p.AngleDegrees,
                p.InitialX, p.InitialY, p.Gravity, p.TimeStep, p.MaxTime,
                p.DragCoefficient == 0 ? null : p.Tau),
            new ExportSummary(result.Landed, result.FlightTime, result.Range, result.MaxHeight, result.MaxPositionError),
            points, exactPoints);
    }

    internal static void RequireFinite(params double[] values)
    {
        if (values.Any(value => !double.IsFinite(value)))
        {
            throw new ArgumentException("Результат содержит NaN или бесконечность; сохранение отменено.");
        }
    }
}

internal sealed record ExportParameters(
    double Mass, double DragCoefficient, double InitialSpeed, double AngleDegrees,
    double InitialX, double InitialY, double Gravity, double TimeStep, double MaxTime, double? Tau);

internal sealed record ExportSummary(
    bool Landed, double ElapsedTime, double HorizontalDisplacement, double SampledMaxHeight, double MaxPositionError);

internal sealed record ExportPoint(double Time, double X, double Y, double VelocityX, double VelocityY)
{
    public static ExportPoint From(SimulationPoint point)
    {
        ArgumentNullException.ThrowIfNull(point);
        SimulationExportDocument.RequireFinite(point.Time, point.X, point.Y, point.VelocityX, point.VelocityY);
        return new(point.Time, point.X, point.Y, point.VelocityX, point.VelocityY);
    }
}
