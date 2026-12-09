using VirtualLab.Core.Models;

namespace VirtualLab.Core.Physics;

/// <summary>
/// Точное решение задачи о броске с линейным сопротивлением (u = t/τ):
/// x = x₀ + vₓ₀·τ·(1 − e^(−u)),
/// y = y₀ + τ·(vᵧ₀ + gτ)·(1 − e^(−u)) − gτt,
/// vₓ = vₓ₀·e^(−u), vᵧ = (vᵧ₀ + gτ)·e^(−u) − gτ.
/// Формулы записаны через функции f(u) и h(u), чтобы при больших τ
/// не терять точность и при τ → ∞ получать параболу.
/// </summary>
public sealed class AnalyticalProjectileSolution
{
    private const double SeriesThreshold = 1e-2;

    private readonly ProjectileParameters _parameters;

    public AnalyticalProjectileSolution(ProjectileParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var errors = parameters.Validate();
        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join(" ", errors), nameof(parameters));
        }

        _parameters = parameters;
    }

    /// <summary>Точное состояние тела в момент времени t ≥ 0.</summary>
    public SimulationPoint At(double time)
    {
        if (!double.IsFinite(time) || time < 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(time), "Время должно быть конечным неотрицательным числом.");
        }

        double tau = _parameters.Tau;
        double g = _parameters.Gravity;
        double vx0 = _parameters.InitialVelocityX;
        double vy0 = _parameters.InitialVelocityY;

        double u = double.IsPositiveInfinity(tau) ? 0.0 : time / tau;
        double decay = Math.Exp(-u);
        double f = F(u);
        double h = H(u);

        double x = _parameters.InitialX + vx0 * time * f;
        double y = _parameters.InitialY + vy0 * time * f - g * time * time * h;
        double vx = vx0 * decay;
        double vy = vy0 * decay - g * time * f;

        return new SimulationPoint(time, x, y, vx, vy);
    }

    /// <summary>f(u) = (1 − e^(−u)) / u, f(0) = 1.</summary>
    internal static double F(double u)
    {
        if (u < SeriesThreshold)
        {
            return 1.0 - u / 2.0 + u * u / 6.0 - u * u * u / 24.0 + u * u * u * u / 120.0;
        }

        // При u ≥ 0.01 прямое вычисление достаточно точно.
        return (1.0 - Math.Exp(-u)) / u;
    }

    /// <summary>h(u) = (u − 1 + e^(−u)) / u², h(0) = 1/2.</summary>
    internal static double H(double u)
    {
        if (u < SeriesThreshold)
        {
            return 0.5 - u / 6.0 + u * u / 24.0 - u * u * u / 120.0 + u * u * u * u / 720.0;
        }

        return (u - 1.0 + Math.Exp(-u)) / (u * u);
    }
}
