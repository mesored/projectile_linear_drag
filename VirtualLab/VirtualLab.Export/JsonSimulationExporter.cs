using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using VirtualLab.Core.Models;

namespace VirtualLab.Export;

public sealed class JsonSimulationExporter : ISimulationExporter
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    public string Name => "JSON";
    public string Extension => "json";
    public string MimeType => "application/json";

    public async Task ExportAsync(SimulationResult result, Stream destination, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destination);
        cancellationToken.ThrowIfCancellationRequested();
        var document = SimulationExportDocument.Create(result);
        await JsonSerializer.SerializeAsync(destination, document, Options, cancellationToken);
    }
}
