using VirtualLab.Core.Models;

namespace VirtualLab.Core.Physics;

/// <summary>
/// Бросок под углом к горизонту с линейным сопротивлением воздуха.
/// Состояние S = [x, y, vₓ, vᵧ]:
/// dx/dt = vₓ; dy/dt = vᵧ; dvₓ/dt = −vₓ/τ; dvᵧ/dt = −g − vᵧ/τ, где τ = m/k.
/// </summary>
public sealed class LinearDragProjectileModel : IPhysicsModel
{
    public const int IndexX = 0;
    public const int IndexY = 1;
    public const int IndexVelocityX = 2;
    public const int IndexVelocityY = 3;

    private readonly ProjectileParameters _parameters;

    public LinearDragProjectileModel(ProjectileParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var errors = parameters.Validate();
        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join(" ", errors), nameof(parameters));
        }

        _parameters = parameters;
        Tau = parameters.Tau;
        Gravity = parameters.Gravity;
    }

    /// <summary>Постоянная времени τ = m / k, с (бесконечность при k = 0).</summary>
    public double Tau { get; }

    /// <summary>Ускорение свободного падения g, м/с².</summary>
    public double Gravity { get; }

    public int StateSize => 4;

    public double[] GetInitialState() =>
    [
        _parameters.InitialX,
        _parameters.InitialY,
        _parameters.InitialVelocityX,
        _parameters.InitialVelocityY
    ];

    public double[] GetDerivatives(double time, IReadOnlyList<double> state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Count != StateSize)
        {
            throw new ArgumentException($"Ожидается вектор состояния из {StateSize} элементов.", nameof(state));
        }

        double vx = state[IndexVelocityX];
        double vy = state[IndexVelocityY];

        // При τ = ∞ (k = 0) слагаемые v/τ равны нулю — обычная парабола.
        double dragX = double.IsPositiveInfinity(Tau) ? 0.0 : vx / Tau;
        double dragY = double.IsPositiveInfinity(Tau) ? 0.0 : vy / Tau;

        return
        [
            vx,
            vy,
            -dragX,
            -Gravity - dragY
        ];
    }
}
