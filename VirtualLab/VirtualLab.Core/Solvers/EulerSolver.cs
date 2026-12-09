using VirtualLab.Core.Physics;

namespace VirtualLab.Core.Solvers;

/// <summary>
/// Явный метод Эйлера 1-го порядка: S(t + Δt) = S + Δt·F(t, S).
/// Используется для сравнения с RK4.
/// </summary>
public sealed class EulerSolver : ISolver
{
    public string Name => "Эйлер (1-й порядок)";

    public int Order => 1;

    public double[] Step(IPhysicsModel model, double time, IReadOnlyList<double> state, double step)
    {
        SolverGuard.Check(model, state, step);

        double[] derivatives = model.GetDerivatives(time, state);
        var next = new double[state.Count];
        for (int i = 0; i < next.Length; i++)
        {
            next[i] = state[i] + step * derivatives[i];
        }

        return next;
    }
}
