using VirtualLab.Core.Models;
using VirtualLab.Core.Physics;
using VirtualLab.Core.Solvers;

namespace VirtualLab.Core.Tests;

public class SolverTests
{
    /// <summary>Ошибка положения в момент t = 2 с после интегрирования с постоянным шагом.</summary>
    private static double PositionErrorAtTwoSeconds(ISolver solver, double step)
    {
        var parameters = TestParameters.WithDrag(step);
        var model = new LinearDragProjectileModel(parameters);
        var exact = new AnalyticalProjectileSolution(parameters).At(2.0);

        double[] state = model.GetInitialState();
        int steps = (int)Math.Round(2.0 / step);
        for (int i = 0; i < steps; i++)
        {
            state = solver.Step(model, i * step, state, step);
        }

        double dx = state[0] - exact.X;
        double dy = state[1] - exact.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    [Fact]
    public void RungeKutta4_MatchesExactSolution()
    {
        Assert.True(PositionErrorAtTwoSeconds(new RungeKutta4Solver(), 0.01) < 1e-8);
    }

    [Fact]
    public void RungeKutta4_HalvingStep_ReducesErrorAbout16Times()
    {
        var solver = new RungeKutta4Solver();
        double ratio = PositionErrorAtTwoSeconds(solver, 0.1) / PositionErrorAtTwoSeconds(solver, 0.05);

        Assert.InRange(ratio, 12.0, 20.0);
    }

    [Fact]
    public void Euler_HalvingStep_ReducesErrorAboutTwice()
    {
        var solver = new EulerSolver();
        double ratio = PositionErrorAtTwoSeconds(solver, 0.1) / PositionErrorAtTwoSeconds(solver, 0.05);

        Assert.InRange(ratio, 1.7, 2.3);
    }

    [Fact]
    public void RungeKutta4_IsMoreAccurateThanEuler()
    {
        Assert.True(PositionErrorAtTwoSeconds(new RungeKutta4Solver(), 0.01)
            < PositionErrorAtTwoSeconds(new EulerSolver(), 0.01));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.1)]
    [InlineData(double.NaN)]
    public void Step_RejectsInvalidStep(double step)
    {
        var model = new LinearDragProjectileModel(TestParameters.WithDrag());

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RungeKutta4Solver().Step(model, 0.0, model.GetInitialState(), step));
    }

    [Fact]
    public void Solvers_ReportOrder()
    {
        Assert.Equal(4, new RungeKutta4Solver().Order);
        Assert.Equal(1, new EulerSolver().Order);
    }
}
