namespace VirtualLab.Core.Models;

/// <summary>
/// Входные параметры броска тела под углом к горизонту с линейным сопротивлением воздуха.
/// Сила сопротивления F = −k·v, постоянная времени τ = m / k.
/// </summary>
/// <param name="Mass">Масса тела m, кг (&gt; 0).</param>
/// <param name="DragCoefficient">Коэффициент линейного сопротивления k, кг/с (≥ 0; 0 — без сопротивления).</param>
/// <param name="InitialSpeed">Модуль начальной скорости v₀, м/с (≥ 0).</param>
/// <param name="AngleDegrees">Угол броска α к горизонту, градусы (от −90 до 90).</param>
/// <param name="InitialX">Начальная координата x₀, м.</param>
/// <param name="InitialY">Начальная высота y₀, м (≥ 0).</param>
/// <param name="Gravity">Ускорение свободного падения g, м/с² (&gt; 0).</param>
/// <param name="TimeStep">Шаг интегрирования Δt, с (&gt; 0).</param>
/// <param name="MaxTime">Предельное время моделирования, с (&gt; 0).</param>
public sealed record ProjectileParameters(
    double Mass,
    double DragCoefficient,
    double InitialSpeed,
    double AngleDegrees,
    double InitialX = 0.0,
    double InitialY = 0.0,
    double Gravity = 9.81,
    double TimeStep = 0.01,
    double MaxTime = 100.0)
{
    /// <summary>Наибольшее допустимое число шагов за один расчёт.</summary>
    public const int MaxSteps = 100_000;

    /// <summary>Постоянная времени τ = m / k, с. При k = 0 — бесконечность (сопротивления нет).</summary>
    public double Tau => DragCoefficient == 0.0 ? double.PositiveInfinity : Mass / DragCoefficient;

    /// <summary>Угол броска в радианах.</summary>
    public double AngleRadians => AngleDegrees * Math.PI / 180.0;

    /// <summary>Горизонтальная составляющая начальной скорости vₓ₀ = v₀·cos α.</summary>
    public double InitialVelocityX => InitialSpeed * Math.Cos(AngleRadians);

    /// <summary>Вертикальная составляющая начальной скорости vᵧ₀ = v₀·sin α.</summary>
    public double InitialVelocityY => InitialSpeed * Math.Sin(AngleRadians);

    /// <summary>
    /// Коэффициент сопротивления шара по формуле Стокса: k = 6πμr.
    /// </summary>
    /// <param name="viscosity">Динамическая вязкость среды μ, Па·с (≥ 0).</param>
    /// <param name="radius">Радиус шара r, м (&gt; 0).</param>
    public static double StokesDragCoefficient(double viscosity, double radius)
    {
        if (!double.IsFinite(viscosity) || viscosity < 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(viscosity), "Вязкость должна быть конечным неотрицательным числом.");
        }

        if (!double.IsFinite(radius) || radius <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), "Радиус должен быть конечным положительным числом.");
        }

        return 6.0 * Math.PI * viscosity * radius;
    }

    /// <summary>
    /// Проверяет параметры и возвращает список ошибок. Пустой список — параметры корректны.
    /// </summary>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        RequirePositive(Mass, "Масса m", errors);
        RequireNonNegative(DragCoefficient, "Коэффициент сопротивления k", errors);
        RequireNonNegative(InitialSpeed, "Начальная скорость v₀", errors);
        RequireFinite(InitialX, "Начальная координата x₀", errors);
        RequireNonNegative(InitialY, "Начальная высота y₀", errors);
        RequirePositive(Gravity, "Ускорение свободного падения g", errors);
        RequirePositive(TimeStep, "Шаг Δt", errors);
        RequirePositive(MaxTime, "Время моделирования", errors);

        if (!double.IsFinite(AngleDegrees) || AngleDegrees < -90.0 || AngleDegrees > 90.0)
        {
            errors.Add("Угол α должен быть в диапазоне от −90° до 90°.");
        }

        if (double.IsFinite(TimeStep) && TimeStep > 0.0 && double.IsFinite(MaxTime) && MaxTime > 0.0)
        {
            if (TimeStep > MaxTime)
            {
                errors.Add("Шаг Δt не может быть больше времени моделирования.");
            }
            else if (Math.Ceiling(MaxTime / TimeStep) > MaxSteps)
            {
                errors.Add($"Слишком много шагов: время моделирования / Δt должно быть не больше {MaxSteps:N0}.");
            }
        }

        return errors;
    }

    private static void RequireFinite(double value, string name, List<string> errors)
    {
        if (!double.IsFinite(value))
        {
            errors.Add($"{name} должна быть конечным числом.");
        }
    }

    private static void RequirePositive(double value, string name, List<string> errors)
    {
        if (!double.IsFinite(value) || value <= 0.0)
        {
            errors.Add($"{name}: требуется конечное число больше нуля.");
        }
    }

    private static void RequireNonNegative(double value, string name, List<string> errors)
    {
        if (!double.IsFinite(value) || value < 0.0)
        {
            errors.Add($"{name}: требуется конечное неотрицательное число.");
        }
    }
}
