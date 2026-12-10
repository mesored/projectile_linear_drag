using VirtualLab.Core.Models;

namespace VirtualLab.Export;

/// <summary>Сохраняет готовый результат Core, не выбирая путь и не закрывая поток вызывающего кода.</summary>
public interface ISimulationExporter
{
    string Name { get; }
    string Extension { get; }
    string MimeType { get; }

    Task ExportAsync(SimulationResult result, Stream destination, CancellationToken cancellationToken = default);
}
