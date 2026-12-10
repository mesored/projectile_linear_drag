using System.Globalization;
using System.Text;
using System.Text.Json;
using VirtualLab.Core.Models;
using VirtualLab.Core.Solvers;
using VirtualLab.Export;
using VirtualLab.UI;

namespace VirtualLab.Integration.Tests;

public class ExportTests
{
    private static SimulationResult Run(double drag = 0.5) =>
        App.CreateEngine(new RungeKutta4Solver()).Run(new(1, drag, 20, 45));

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    public async Task Json_ExportsParametersSummaryAndBothTrajectories(double drag)
    {
        var result = Run(drag);
        using var stream = new MemoryStream();
        await new JsonSimulationExporter().ExportAsync(result, stream);
        Assert.True(stream.CanWrite);
        stream.Position = 0;
        using var document = await JsonDocument.ParseAsync(stream);
        var root = document.RootElement;

        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(result.SolverName, root.GetProperty("solverName").GetString());
        var parameters = root.GetProperty("parameters");
        Assert.Equal(drag, parameters.GetProperty("dragCoefficient").GetDouble());
        Assert.Equal(result.Parameters.TimeStep, parameters.GetProperty("timeStep").GetDouble());
        if (drag == 0)
            Assert.Equal(JsonValueKind.Null, parameters.GetProperty("tau").ValueKind);
        else
            Assert.Equal(result.Parameters.Tau, parameters.GetProperty("tau").GetDouble());

        var summary = root.GetProperty("summary");
        Assert.True(summary.GetProperty("landed").GetBoolean());
        Assert.Equal(result.FlightTime, summary.GetProperty("elapsedTime").GetDouble());
        Assert.Equal(result.MaxHeight, summary.GetProperty("sampledMaxHeight").GetDouble());
        var numeric = root.GetProperty("points");
        var exact = root.GetProperty("exactPoints");
        Assert.Equal(result.Points.Count, numeric.GetArrayLength());
        Assert.Equal(result.ExactPoints.Count, exact.GetArrayLength());
        for (int i = 0; i < result.Points.Count; i++)
        {
            Assert.Equal(result.Points[i].Time, numeric[i].GetProperty("time").GetDouble());
            Assert.Equal(result.Points[i].Y, numeric[i].GetProperty("y").GetDouble());
            Assert.Equal(result.ExactPoints[i].VelocityY, exact[i].GetProperty("velocityY").GetDouble());
        }
    }

    [Fact]
    public async Task Json_PreservesTimeLimitStatus()
    {
        var result = App.CreateEngine(new EulerSolver()).Run(new(1, 0.5, 20, 45, MaxTime: 0.5));
        using var stream = new MemoryStream();
        await new JsonSimulationExporter().ExportAsync(result, stream);
        stream.Position = 0;
        using var document = await JsonDocument.ParseAsync(stream);
        var summary = document.RootElement.GetProperty("summary");
        Assert.False(summary.GetProperty("landed").GetBoolean());
        Assert.Equal(0.5, summary.GetProperty("elapsedTime").GetDouble());
    }

    [Theory]
    [InlineData("ru-RU")]
    [InlineData("en-US")]
    public async Task Csv_IsRectangularAndRoundTripsNumbersInAnyCulture(string culture)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var result = Run();
            using var stream = new MemoryStream();
            await new CsvSimulationExporter().ExportAsync(result, stream);
            Assert.True(stream.CanWrite);
            Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, stream.ToArray()[..3]);
            var lines = Encoding.UTF8.GetString(stream.ToArray()).TrimStart('\uFEFF')
                .Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
            var header = lines[0].Split(',');
            Assert.Equal(result.Points.Count + 1, lines.Length);
            Assert.Contains("exact_vy_m_per_s", header);
            for (int i = 1; i < lines.Length; i++)
            {
                var cells = lines[i].Split(',');
                Assert.Equal(header.Length, cells.Length);
                double Value(string name) => double.Parse(cells[Array.IndexOf(header, name)], CultureInfo.InvariantCulture);
                Assert.Equal(result.Points[i - 1].Time, Value("t_s"));
                Assert.Equal(result.Points[i - 1].X, Value("x_m"));
                Assert.Equal(result.ExactPoints[i - 1].Y, Value("exact_y_m"));
                Assert.Equal(result.Range, Value("horizontal_displacement_m"));
            }
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [Fact]
    public async Task Csv_QuotesCommasQuotesAndLineBreaks()
    {
        var result = Run() with { SolverName = "Метод, \"тест\"\nRK4" };
        using var stream = new MemoryStream();
        await new CsvSimulationExporter().ExportAsync(result, stream);
        Assert.Contains("\"Метод, \"\"тест\"\"\nRK4\"", Encoding.UTF8.GetString(stream.ToArray()));
    }

    [Fact]
    public async Task Csv_NoDragLeavesTauEmpty()
    {
        using var stream = new MemoryStream();
        await new CsvSimulationExporter().ExportAsync(Run(0), stream);
        var rows = Encoding.UTF8.GetString(stream.ToArray()).TrimStart('\uFEFF').Split("\r\n");
        int index = Array.IndexOf(rows[0].Split(','), "tau_s");
        Assert.Equal("", rows[1].Split(',')[index]);
        Assert.DoesNotContain("Infinity", Encoding.UTF8.GetString(stream.ToArray()));
    }

    public static TheoryData<ISimulationExporter> Exporters => new()
    {
        new CsvSimulationExporter(), new JsonSimulationExporter()
    };

    [Theory]
    [MemberData(nameof(Exporters))]
    public async Task Export_RejectsMismatchedTrajectoriesBeforeWriting(ISimulationExporter exporter)
    {
        using var stream = new MemoryStream();
        var result = Run() with { ExactPoints = [] };
        await Assert.ThrowsAsync<ArgumentException>(() => exporter.ExportAsync(result, stream));
        Assert.Equal(0, stream.Length);
    }

    [Theory]
    [MemberData(nameof(Exporters))]
    public async Task Export_RejectsNonFiniteValuesBeforeWriting(ISimulationExporter exporter)
    {
        using var stream = new MemoryStream();
        var result = Run() with { MaxPositionError = double.NaN };
        await Assert.ThrowsAsync<ArgumentException>(() => exporter.ExportAsync(result, stream));
        Assert.Equal(0, stream.Length);
    }

    [Theory]
    [MemberData(nameof(Exporters))]
    public async Task Export_HonorsCancellationBeforeWriting(ISimulationExporter exporter)
    {
        using var stream = new MemoryStream();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => exporter.ExportAsync(Run(), stream, cancellation.Token));
        Assert.Equal(0, stream.Length);
    }

    [Theory]
    [MemberData(nameof(Exporters))]
    public async Task Export_PropagatesWriteFailures(ISimulationExporter exporter)
    {
        using var stream = new FailingStream();
        await Assert.ThrowsAsync<IOException>(() => exporter.ExportAsync(Run(), stream));
    }

    private sealed class FailingStream : MemoryStream
    {
        public override void Write(byte[] buffer, int offset, int count) => throw new IOException("No space");
        public override void Write(ReadOnlySpan<byte> buffer) => throw new IOException("No space");
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            Task.FromException(new IOException("No space"));
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) =>
            ValueTask.FromException(new IOException("No space"));
    }
}
