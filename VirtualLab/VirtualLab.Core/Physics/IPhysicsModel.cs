namespace VirtualLab.Core.Physics;

/// <summary>
/// Физическая модель в виде системы ОДУ первого порядка dS/dt = F(t, S).
/// </summary>
public interface IPhysicsModel
{
    /// <summary>Размерность вектора состояния.</summary>
    int StateSize { get; }

    /// <summary>Начальное состояние S(0).</summary>
    double[] GetInitialState();

    /// <summary>
    /// Правая часть системы: производные состояния F(t, S).
    /// </summary>
    /// <param name="time">Время t, с.</param>
    /// <param name="state">Вектор состояния S.</param>
    double[] GetDerivatives(double time, IReadOnlyList<double> state);
}
