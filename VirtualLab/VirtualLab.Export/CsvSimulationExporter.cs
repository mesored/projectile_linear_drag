using System.Globalization;
using System.Text;
using VirtualLab.Core.Models;

namespace VirtualLab.Export;

public sealed class CsvSimulationExporter : ISimulationExporter
{
    public string Name => "CSV";
    public string Extension => "csv";
    public string MimeType => "text/csv";

    public async Task ExportAsync(SimulationResult result, Stream destination, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destination);
        cancellationToken.ThrowIfCancellationRequested();
        var document = SimulationExportDocument.Create(result);
        var p = document.Parameters;
        var s = document.Summary;
        string metadata = string.Join(",", "1", Escape(document.SolverName),
            Number(p.Mass), Number(p.DragCoefficient), Number(p.InitialSpeed), Number(p.AngleDegrees),
            Number(p.InitialX), Number(p.InitialY), Number(p.Gravity), Number(p.TimeStep), Number(p.MaxTime),
            p.Tau is { } tau ? Number(tau) : "", s.Landed ? "true" : "false",
            Number(s.ElapsedTime), Number(s.HorizontalDisplacement), Number(s.SampledMaxHeight), Number(s.MaxPositionError));

        // BOM позволяет табличным редакторам распознать UTF-8 и русское название метода.
        await using var writer = new StreamWriter(destination, new UTF8Encoding(true), 4096, leaveOpen: true);
        writer.NewLine = "\r\n";
        await writer.WriteLineAsync(("schema_version,solver,mass_kg,drag_kg_per_s,initial_speed_m_per_s,angle_degrees," +
            "initial_x_m,initial_y_m,gravity_m_per_s2,time_step_s,max_time_s,tau_s,landed,elapsed_time_s," +
            "horizontal_displacement_m,sampled_max_height_m,max_position_error_m," +
            "t_s,x_m,y_m,vx_m_per_s,vy_m_per_s,exact_x_m,exact_y_m,exact_vx_m_per_s,exact_vy_m_per_s").AsMemory(), cancellationToken);

        for (int i = 0; i < document.Points.Count; i++)
        {
            var point = document.Points[i];
            var exact = document.ExactPoints[i];
            string row = metadata + "," + string.Join(",",
                Number(point.Time), Number(point.X), Number(point.Y), Number(point.VelocityX), Number(point.VelocityY),
                Number(exact.X), Number(exact.Y), Number(exact.VelocityX), Number(exact.VelocityY));
            await writer.WriteLineAsync(row.AsMemory(), cancellationToken);
        }

        await writer.FlushAsync(cancellationToken);
    }

    private static string Number(double value) => value.ToString("G17", CultureInfo.InvariantCulture);

    private static string Escape(string value) =>
        value.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
}
