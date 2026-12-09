using VirtualLab.Core.Physics;

namespace VirtualLab.Core.Solvers;

/// <summary>Общие проверки аргументов численных методов.</summary>
internal static class SolverGuard
{
    public static void Check(IPhysicsModel model, IReadOnlyList<double> state, double step)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(state);

        if (state.Count != model.StateSize)
        {
            throw new ArgumentException($"Ожидается вектор состояния из {model.StateSize} элементов.", nameof(state));
        }

        if (!double.IsFinite(step) || step <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(step), "Шаг должен быть конечным положительным числом.");
        }
    }
}
