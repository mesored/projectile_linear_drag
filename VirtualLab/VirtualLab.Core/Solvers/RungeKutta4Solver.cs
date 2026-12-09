using VirtualLab.Core.Physics;

namespace VirtualLab.Core.Solvers;

/// <summary>
/// Классический метод Рунге — Кутты 4-го порядка:
/// k₁ = F(t, S); k₂ = F(t + Δt/2, S + Δt·k₁/2); k₃ = F(t + Δt/2, S + Δt·k₂/2);
/// k₄ = F(t + Δt, S + Δt·k₃); S(t + Δt) = S + Δt·(k₁ + 2k₂ + 2k₃ + k₄)/6.
/// </summary>
public sealed class RungeKutta4Solver : ISolver
{
    public string Name => "Рунге — Кутта 4-го порядка (RK4)";

    public int Order => 4;

    public double[] Step(IPhysicsModel model, double time, IReadOnlyList<double> state, double step)
    {
        SolverGuard.Check(model, state, step);

        int n = state.Count;
        double half = step / 2.0;

        double[] k1 = model.GetDerivatives(time, state);
        double[] k2 = model.GetDerivatives(time + half, Shift(state, k1, half));
        double[] k3 = model.GetDerivatives(time + half, Shift(state, k2, half));
        double[] k4 = model.GetDerivatives(time + step, Shift(state, k3, step));

        var next = new double[n];
        for (int i = 0; i < n; i++)
        {
            next[i] = state[i] + step * (k1[i] + 2.0 * k2[i] + 2.0 * k3[i] + k4[i]) / 6.0;
        }

        return next;
    }

    private static double[] Shift(IReadOnlyList<double> state, double[] derivatives, double factor)
    {
        var shifted = new double[state.Count];
        for (int i = 0; i < shifted.Length; i++)
        {
            shifted[i] = state[i] + factor * derivatives[i];
        }

        return shifted;
    }
}
