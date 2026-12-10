using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using VirtualLab.Core.Models;
using VirtualLab.Core.Simulation;
using VirtualLab.Export;
using VirtualLab.UI.Controls;

namespace VirtualLab.UI.Views;

/// <summary>
/// Главное окно стенда: читает и проверяет ввод, вызывает <see cref="SimulationEngine"/>,
/// показывает траектории, итоговые величины и анимацию.
/// Расчёт (GetDerivatives, шаги solver) выполняется только в VirtualLab.Core.
/// </summary>
public partial class MainWindow : Window
{
    private static readonly IBrush NumericBrush = new ImmutableSolidColorBrush(Color.FromRgb(31, 119, 180));
    private static readonly IBrush ExactBrush = new ImmutableSolidColorBrush(Color.FromRgb(255, 127, 14));
    private static readonly IBrush NoDragBrush = new ImmutableSolidColorBrush(Color.FromRgb(150, 150, 150));
    private static readonly IBrush ErrorBorderBrush = new ImmutableSolidColorBrush(Color.FromRgb(179, 38, 30));

    /// <summary>Длительность анимации всего полёта на экране, с.</summary>
    private const double AnimationSeconds = 4.0;

    private readonly IReadOnlyList<SimulationEngine> _engines;
    private readonly IReadOnlyList<ISimulationExporter> _exporters;
    private readonly DispatcherTimer _animationTimer;
    private readonly Stopwatch _animationClock = new();

    private SimulationResult? _result;
    private SimulationResult? _noDragResult;

    /// <summary>Конструктор для дизайнера XAML: окно без расчётного модуля.</summary>
    public MainWindow()
        : this(Array.Empty<SimulationEngine>(), Array.Empty<ISimulationExporter>())
    {
    }

    /// <param name="engines">Расчётные сценарии Core — по одному на численный метод.</param>
    public MainWindow(IReadOnlyList<SimulationEngine> engines, IReadOnlyList<ISimulationExporter> exporters)
    {
        _engines = engines ?? throw new ArgumentNullException(nameof(engines));
        _exporters = exporters ?? throw new ArgumentNullException(nameof(exporters));
        InitializeComponent();

        MethodBox.ItemsSource = _engines.Select(engine => engine.Solver.Name).ToList();
        MethodBox.SelectedIndex = _engines.Count > 0 ? 0 : -1;
        CalculateButton.IsEnabled = _engines.Count > 0;
        ExportFormatBox.ItemsSource = _exporters.Select(exporter => exporter.Name).ToList();
        ExportFormatBox.SelectedIndex = _exporters.Count > 0 ? 0 : -1;
        StatusText.Text = _engines.Count > 0
            ? "Готово к расчёту."
            : "Расчётный модуль не подключён.";

        _animationTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _animationTimer.Tick += OnAnimationTick;
        Closed += (_, _) => _animationTimer.Stop();
    }

    private void OnCalculateClick(object? sender, RoutedEventArgs e)
    {
        StopAnimation();

        // Старый результат нельзя принять за результат нового неудачного расчёта.
        _result = null;
        _noDragResult = null;
        ExportButton.IsEnabled = false;
        AnimateButton.IsEnabled = false;
        ResultText.Text = string.Empty;
        UpdatePlot();

        if (!TryReadParameters(out var parameters))
        {
            return;
        }

        var engine = _engines[Math.Max(0, MethodBox.SelectedIndex)];

        try
        {
            _result = engine.Run(parameters);
            _noDragResult = parameters.DragCoefficient > 0
                ? engine.Run(parameters with { DragCoefficient = 0.0 })
                : null;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            _result = null;
            _noDragResult = null;
            ErrorText.Text = ex.Message;
            UpdatePlot();
            ResultText.Text = string.Empty;
            StatusText.Text = "Расчёт не выполнен.";
            AnimateButton.IsEnabled = false;
            return;
        }

        UpdatePlot();
        ShowResults();
        AnimateButton.IsEnabled = _result.Points.Count > 1;
        ExportButton.IsEnabled = _exporters.Count > 0;
        StatusText.Text = $"Расчёт выполнен: {_result.Points.Count} точек, метод — {_result.SolverName}.";
    }

    private async void OnExportClick(object? sender, RoutedEventArgs e)
    {
        if (_result is not { } result || ExportFormatBox.SelectedIndex < 0)
        {
            return;
        }

        var exporter = _exporters[ExportFormatBox.SelectedIndex];
        ExportButton.IsEnabled = false;
        try
        {
            if (!StorageProvider.CanSave)
            {
                ErrorText.Text = "В этой среде недоступен диалог сохранения файлов.";
                return;
            }

            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = $"Сохранить результат в {exporter.Name}",
                SuggestedFileName = $"projectile-linear-drag.{exporter.Extension}",
                DefaultExtension = exporter.Extension,
                ShowOverwritePrompt = true,
                FileTypeChoices = [new FilePickerFileType(exporter.Name)
                {
                    Patterns = [$"*.{exporter.Extension}"],
                    MimeTypes = [exporter.MimeType]
                }]
            });

            if (file is null)
            {
                StatusText.Text = "Сохранение отменено.";
                return;
            }

            string fileName = file.Name;
            using (file)
            {
                await using var stream = await file.OpenWriteAsync();
                if (stream.CanSeek)
                {
                    stream.SetLength(0);
                }

                await exporter.ExportAsync(result, stream);
            }

            ErrorText.Text = string.Empty;
            StatusText.Text = $"Результат сохранён: {fileName} ({exporter.Name}).";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidOperationException)
        {
            ErrorText.Text = $"Не удалось сохранить файл: {ex.Message}";
            StatusText.Text = "Сохранение не выполнено.";
        }
        finally
        {
            ExportButton.IsEnabled = _result is not null && _exporters.Count > 0;
        }
    }

    private void OnStokesClick(object? sender, RoutedEventArgs e)
    {
        var errors = new List<string>();
        bool ok = TryRead(ViscosityBox, "Вязкость μ", errors, out double viscosity)
                  & TryRead(RadiusBox, "Радиус r", errors, out double radius);

        if (!ok)
        {
            ErrorText.Text = string.Join(Environment.NewLine, errors);
            return;
        }

        try
        {
            double k = ProjectileParameters.StokesDragCoefficient(viscosity, radius);
            DragBox.Text = k.ToString("G6", CultureInfo.InvariantCulture);
            ErrorText.Text = string.Empty;
            StatusText.Text = $"k = 6πμr = {k:G6} кг/с.";
        }
        catch (ArgumentOutOfRangeException ex)
        {
            ErrorText.Text = ex.Message;
        }
    }

    private void OnDisplayOptionClick(object? sender, RoutedEventArgs e) => UpdatePlot();

    private void OnAnimateClick(object? sender, RoutedEventArgs e)
    {
        if (_result is null || _result.Points.Count < 2)
        {
            return;
        }

        if (_animationTimer.IsEnabled)
        {
            StopAnimation();
            return;
        }

        _animationClock.Restart();
        _animationTimer.Start();
        AnimateButton.Content = "Стоп";
    }

    private void OnResetClick(object? sender, RoutedEventArgs e)
    {
        StopAnimation();
        _result = null;
        _noDragResult = null;
        MassBox.Text = "1";
        DragBox.Text = "0.5";
        ViscosityBox.Text = "1.5";
        RadiusBox.Text = "0.02";
        SpeedBox.Text = "20";
        AngleBox.Text = "45";
        HeightBox.Text = "0";
        GravityBox.Text = "9.81";
        StepBox.Text = "0.01";
        MaxTimeBox.Text = "100";
        MethodBox.SelectedIndex = _engines.Count > 0 ? 0 : -1;
        ShowExactBox.IsChecked = true;
        ShowNoDragBox.IsChecked = true;
        EqualAxesBox.IsChecked = true;
        foreach (var box in InputBoxes())
        {
            box.ClearValue(TextBox.BorderBrushProperty);
        }

        ErrorText.Text = string.Empty;
        ResultText.Text = string.Empty;
        AnimateButton.IsEnabled = false;
        ExportButton.IsEnabled = false;
        StatusText.Text = "Параметры сброшены.";
        UpdatePlot();
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        if (_result is null)
        {
            StopAnimation();
            return;
        }

        var points = _result.Points;
        double duration = points[^1].Time;
        double modelTime = _animationClock.Elapsed.TotalSeconds / AnimationSeconds * duration;

        if (modelTime >= duration)
        {
            PlotView.SetMarker(points[^1].X, points[^1].Y);
            StatusText.Text = FormatState(points[^1]);
            StopAnimation(keepMarker: true);
            return;
        }

        var point = points[FindIndexAtTime(points, modelTime)];
        PlotView.SetMarker(point.X, point.Y);
        StatusText.Text = FormatState(point);
    }

    /// <summary>Перестраивает график по последнему результату и флажкам отображения.</summary>
    private void UpdatePlot()
    {
        PlotView.EqualAxisScale = EqualAxesBox.IsChecked == true;
        ScaleHintText.IsVisible = !PlotView.EqualAxisScale;

        if (_result is null)
        {
            PlotView.SetSeries(Array.Empty<PlotSeries>());
            return;
        }

        var series = new List<PlotSeries>();

        if (_noDragResult is not null && ShowNoDragBox.IsChecked == true)
        {
            series.Add(new PlotSeries("Без сопротивления", ToPoints(_noDragResult.Points), NoDragBrush, 1.5, Dashed: true));
        }

        series.Add(new PlotSeries("Численное решение", ToPoints(_result.Points), NumericBrush, 2.5));

        if (ShowExactBox.IsChecked == true)
        {
            series.Add(new PlotSeries("Точное решение", ToPoints(_result.ExactPoints), ExactBrush, 1.5, Dashed: true));
        }

        PlotView.SetSeries(series);
    }

    private void ShowResults()
    {
        if (_result is null)
        {
            return;
        }

        var p = _result.Parameters;
        string tau = double.IsPositiveInfinity(p.Tau) ? "∞ (без сопротивления)" : $"{p.Tau:F3} с";
        string landed = _result.Landed ? "тело приземлилось" : "тело не долетело до земли за время моделирования";

        var lines = new List<string>
        {
            $"Начальный угол: {p.AngleDegrees:G6}°",
            $"τ = m/k = {tau};   {landed}",
            $"{(_result.Landed ? "Время полёта" : "Время расчёта")}: {_result.FlightTime:F3} с",
            $"{(_result.Landed ? "Дальность" : "Перемещение к концу расчёта")}: {_result.Range:F3} м",
            $"Максимальная высота по точкам: {_result.MaxHeight:F3} м",
            $"Расхождение с точным решением: {_result.MaxPositionError:E2} м"
        };

        if (_noDragResult is not null)
        {
            string scope = _noDragResult.Landed ? "Без сопротивления" : "Без сопротивления (к концу расчёта)";
            lines.Add($"{scope}: перемещение {_noDragResult.Range:F3} м, высота по точкам {_noDragResult.MaxHeight:F3} м, время {_noDragResult.FlightTime:F3} с");
        }

        ResultText.Text = string.Join(Environment.NewLine, lines);
    }

    /// <summary>Читает поля ввода. Ошибки формата и диапазона показываются без исключений.</summary>
    private bool TryReadParameters(out ProjectileParameters parameters)
    {
        parameters = null!;
        var errors = new List<string>();

        bool ok = TryRead(MassBox, "Масса m", errors, out double mass)
                  & TryRead(DragBox, "Коэффициент k", errors, out double drag)
                  & TryRead(SpeedBox, "Скорость v₀", errors, out double speed)
                  & TryRead(AngleBox, "Угол α", errors, out double angle)
                  & TryRead(HeightBox, "Высота y₀", errors, out double height)
                  & TryRead(GravityBox, "Ускорение g", errors, out double gravity)
                  & TryRead(StepBox, "Шаг Δt", errors, out double step)
                  & TryRead(MaxTimeBox, "Время моделирования", errors, out double maxTime);

        if (ok)
        {
            parameters = new ProjectileParameters(mass, drag, speed, angle, 0.0, height, gravity, step, maxTime);
            errors.AddRange(parameters.Validate());
        }

        if (errors.Count > 0)
        {
            ErrorText.Text = string.Join(Environment.NewLine, errors);
            StatusText.Text = "Исправьте параметры.";
            return false;
        }

        ErrorText.Text = string.Empty;
        return true;
    }

    private bool TryRead(TextBox box, string name, List<string> errors, out double value)
    {
        string text = (box.Text ?? string.Empty).Trim().Replace(',', '.');

        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value))
        {
            box.ClearValue(TextBox.BorderBrushProperty);
            return true;
        }

        box.BorderBrush = ErrorBorderBrush;
        errors.Add($"{name}: введите число (например, 9.81).");
        return false;
    }

    private IEnumerable<TextBox> InputBoxes() =>
        [MassBox, DragBox, ViscosityBox, RadiusBox, SpeedBox, AngleBox, HeightBox, GravityBox, StepBox, MaxTimeBox];

    private void StopAnimation(bool keepMarker = false)
    {
        _animationTimer.Stop();
        _animationClock.Reset();
        AnimateButton.Content = "Анимация";
        if (!keepMarker)
        {
            PlotView.ClearMarker();
        }
    }

    private static int FindIndexAtTime(IReadOnlyList<SimulationPoint> points, double time)
    {
        int low = 0;
        int high = points.Count - 1;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            if (points[middle].Time <= time)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        return low;
    }

    private static IReadOnlyList<Point> ToPoints(IReadOnlyList<SimulationPoint> points) =>
        points.Select(p => new Point(p.X, p.Y)).ToList();

    private static string FormatState(SimulationPoint point) =>
        $"t = {point.Time:F2} с   x = {point.X:F2} м   y = {point.Y:F2} м   |v| = {point.Speed:F2} м/с";
}
