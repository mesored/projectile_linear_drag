using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using VirtualLab.Core.Simulation;
using VirtualLab.Core.Solvers;
using VirtualLab.UI.Views;

namespace VirtualLab.UI;

/// <summary>
/// Точка сборки приложения (Composition Root).
/// Пока окно получает расчётные сценарии напрямую; оформление CreateEngine()
/// и подключение экспорта выполняются в PR интеграции.
/// </summary>
public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var engines = new[]
            {
                new SimulationEngine(new RungeKutta4Solver()),
                new SimulationEngine(new EulerSolver())
            };

            desktop.MainWindow = new MainWindow(engines);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
