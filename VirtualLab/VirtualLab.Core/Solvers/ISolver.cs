using VirtualLab.Core.Physics;

namespace VirtualLab.Core.Solvers;

/// <summary>
/// Численный метод интегрирования системы ОДУ: один шаг S(t) → S(t + Δt).
/// </summary>
public interface ISolver
{
    /// <summary>Название метода для отображения.</summary>
    string Name { get; }

    /// <summary>Порядок точности метода.</summary>
    int Order { get; }

    /// <summary>Выполняет один шаг интегрирования.</summary>
    /// <param name="model">Физическая модель с правой частью системы.</param>
    /// <param name="time">Текущее время t.</param>
    /// <param name="state">Состояние S(t).</param>
    /// <param name="step">Шаг Δt &gt; 0.</param>
    /// <returns>Новое состояние S(t + Δt).</returns>
    double[] Step(IPhysicsModel model, double time, IReadOnlyList<double> state, double step);
}
