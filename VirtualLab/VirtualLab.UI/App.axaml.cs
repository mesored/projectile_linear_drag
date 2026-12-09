using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;

namespace VirtualLab.UI;

/// <summary>
/// Точка сборки приложения (Composition Root).
/// В каркасе открывается временное окно; MainWindow добавляется в PR UI,
/// связывание слоёв через CreateEngine() — в PR интеграции.
/// </summary>
public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new Window
            {
                Title = "VirtualLab — Бросок с линейным сопротивлением воздуха",
                Width = 640,
                Height = 360,
                Content = new TextBlock
                {
                    Text = "Каркас решения VirtualLab. Окно стенда будет добавлено в PR UI.",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
