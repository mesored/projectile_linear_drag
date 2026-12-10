using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using VirtualLab.UI;

[assembly: AvaloniaTestApplication(typeof(VirtualLab.Integration.Tests.TestAppBuilder))]

namespace VirtualLab.Integration.Tests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
