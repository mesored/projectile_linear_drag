using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using VirtualLab.Core.Simulation;
using VirtualLab.Core.Solvers;
using VirtualLab.Export;
using VirtualLab.UI.Views;

namespace VirtualLab.UI;

/// <summary>
/// Точка сборки приложения (Composition Root).
/// Создание solver и экспортёров сосредоточено здесь; окно получает готовые зависимости.
/// </summary>
public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = CreateMainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }

    public static SimulationEngine CreateEngine(ISolver solver) => new(solver);

    public static MainWindow CreateMainWindow() => new(
        [CreateEngine(new RungeKutta4Solver()), CreateEngine(new EulerSolver())],
        [new CsvSimulationExporter(), new JsonSimulationExporter()]);
}
