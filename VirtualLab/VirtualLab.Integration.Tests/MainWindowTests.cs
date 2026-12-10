using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using VirtualLab.UI;
using VirtualLab.UI.Controls;

namespace VirtualLab.Integration.Tests;

public class MainWindowTests
{
    private static T Control<T>(Window window, string name) where T : Control => window.FindControl<T>(name)!;
    private static void Click(Window window, string name) =>
        Control<Button>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    [AvaloniaFact]
    public void CompositionRoot_ConnectsBothMethodsAndFormats()
    {
        var window = App.CreateMainWindow();
        try
        {
            window.Show();
            Assert.Equal(2, Control<ComboBox>(window, "MethodBox").ItemCount);
            Assert.Equal(2, Control<ComboBox>(window, "ExportFormatBox").ItemCount);
            Assert.False(Control<Button>(window, "ExportButton").IsEnabled);
            Click(window, "CalculateButton");
            Assert.True(Control<Button>(window, "ExportButton").IsEnabled);
            Assert.True(Control<Button>(window, "AnimateButton").IsEnabled);
            Assert.Contains("19.809", Control<SelectableTextBlock>(window, "ResultText").Text!.Replace(',', '.'));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ScaleOption_ChangesOnlyThePlotAndResetRestoresEqualAxes()
    {
        var window = App.CreateMainWindow();
        try
        {
            window.Show();
            Control<TextBox>(window, "MassBox").Text = "10";
            Control<TextBox>(window, "DragBox").Text = "30";
            Control<TextBox>(window, "SpeedBox").Text = "30";
            Control<TextBox>(window, "AngleBox").Text = "10";
            Click(window, "CalculateButton");
            var resultText = Control<SelectableTextBlock>(window, "ResultText").Text;
            Assert.Contains("Начальный угол: 10°", resultText);
            Assert.Contains("8.904", resultText!.Replace(',', '.'));
            var plot = Control<SimulationPlotView>(window, "PlotView");
            Assert.True(plot.EqualAxisScale);
            Assert.False(Control<TextBlock>(window, "ScaleHintText").IsVisible);

            var option = Control<CheckBox>(window, "EqualAxesBox");
            option.IsChecked = false;
            option.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.False(plot.EqualAxisScale);
            Assert.True(Control<TextBlock>(window, "ScaleHintText").IsVisible);
            Assert.Equal(resultText, Control<SelectableTextBlock>(window, "ResultText").Text);
            Assert.True(Control<Button>(window, "ExportButton").IsEnabled);

            Click(window, "ResetButton");
            Assert.True(plot.EqualAxisScale);
            Assert.True(option.IsChecked);
            Assert.False(Control<TextBlock>(window, "ScaleHintText").IsVisible);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void InvalidInput_DoesNotLeaveAnExportableStaleResult()
    {
        var window = App.CreateMainWindow();
        try
        {
            window.Show();
            Click(window, "CalculateButton");
            Control<TextBox>(window, "MassBox").Text = "abc";
            Click(window, "CalculateButton");
            Assert.Contains("Масса", Control<TextBlock>(window, "ErrorText").Text);
            Assert.False(Control<Button>(window, "ExportButton").IsEnabled);
            Assert.False(Control<Button>(window, "AnimateButton").IsEnabled);
            Assert.Equal("", Control<SelectableTextBlock>(window, "ResultText").Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void CommaInputAndEuler_WorkThroughTheSameWindow()
    {
        var window = App.CreateMainWindow();
        try
        {
            window.Show();
            Control<TextBox>(window, "DragBox").Text = "0,5";
            Control<ComboBox>(window, "MethodBox").SelectedIndex = 1;
            Click(window, "CalculateButton");
            Assert.Equal("", Control<TextBlock>(window, "ErrorText").Text);
            Assert.Contains("Эйлер", Control<TextBlock>(window, "StatusText").Text);
            Assert.True(Control<Button>(window, "ExportButton").IsEnabled);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TimeLimit_IsNotPresentedAsCompletedFlight()
    {
        var window = App.CreateMainWindow();
        try
        {
            window.Show();
            Control<TextBox>(window, "MaxTimeBox").Text = "0.5";
            Click(window, "CalculateButton");
            var text = Control<SelectableTextBlock>(window, "ResultText").Text!;
            Assert.Contains("Время расчёта", text);
            Assert.Contains("Перемещение к концу расчёта", text);
            Assert.DoesNotContain("Время полёта:", text);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Reset_ClearsResultsAndRestoresMethodAndStokesInputs()
    {
        var window = App.CreateMainWindow();
        try
        {
            window.Show();
            Click(window, "CalculateButton");
            Click(window, "AnimateButton");
            Control<ComboBox>(window, "MethodBox").SelectedIndex = 1;
            Control<TextBox>(window, "ViscosityBox").Text = "7";
            Control<TextBox>(window, "RadiusBox").Text = "8";
            Click(window, "ResetButton");
            Assert.Equal(0, Control<ComboBox>(window, "MethodBox").SelectedIndex);
            Assert.Equal("1.5", Control<TextBox>(window, "ViscosityBox").Text);
            Assert.Equal("0.02", Control<TextBox>(window, "RadiusBox").Text);
            Assert.Equal("Анимация", Control<Button>(window, "AnimateButton").Content);
            Assert.False(Control<Button>(window, "ExportButton").IsEnabled);
            Assert.Equal("", Control<SelectableTextBlock>(window, "ResultText").Text);
        }
        finally { window.Close(); }
    }
}
