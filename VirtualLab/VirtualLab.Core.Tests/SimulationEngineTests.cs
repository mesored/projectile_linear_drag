using VirtualLab.Core.Models;
using VirtualLab.Core.Simulation;
using VirtualLab.Core.Solvers;

namespace VirtualLab.Core.Tests;

public class SimulationEngineTests
{
    private static readonly SimulationEngine Engine = new(new RungeKutta4Solver());

    [Fact]
    public void Run_StartsAtInitialStateAndEndsOnGround()
    {
        var result = Engine.Run(TestParameters.WithDrag());

        Assert.True(result.Landed);
        Assert.Equal(0.0, result.Points[0].Time, 12);
        Assert.Equal(0.0, result.Points[0].Y, 12);
        Assert.Equal(0.0, result.Points[^1].Y, 6);
        Assert.Equal(result.Points.Count, result.ExactPoints.Count);
    }

    [Fact]
    public void Run_TimeIncreasesMonotonically()
    {
        var points = Engine.Run(TestParameters.WithDrag()).Points;

        for (int i = 1; i < points.Count; i++)
        {
            Assert.True(points[i].Time > points[i - 1].Time);
        }
    }

    [Fact]
    public void Run_NumericalTrajectoryMatchesExactSolution()
    {
        var result = Engine.Run(TestParameters.WithDrag());

        Assert.True(result.MaxPositionError < 1e-6, $"Ошибка {result.MaxPositionError}");
    }

    [Fact]
    public void Run_WithoutDrag_GivesTextbookRangeAndHeight()
    {
        // Дальность v₀²·sin 2α / g и высота v₀²·sin²α / (2g) для v₀ = 10 м/с, α = 45°.
        var result = Engine.Run(TestParameters.WithoutDrag());

        Assert.Equal(100.0 / 9.81, result.Range, 1e-4);
        Assert.Equal(100.0 * 0.5 / (2.0 * 9.81), result.MaxHeight, 1e-4);
        Assert.Equal(2.0 * 10.0 * Math.Sin(Math.PI / 4.0) / 9.81, result.FlightTime, 1e-4);
    }

    [Fact]
    public void Run_WithDrag_FliesShorterAndLowerThanWithoutDrag()
    {
        var withoutDrag = Engine.Run(TestParameters.WithoutDrag());
        var withDrag = Engine.Run(TestParameters.WithoutDrag() with { DragCoefficient = 0.5 });

        Assert.True(withDrag.Range < withoutDrag.Range);
        Assert.True(withDrag.MaxHeight < withoutDrag.MaxHeight);
    }

    [Fact]
    public void Run_WithDrag_DescendsSteeperThanItRises()
    {
        var parameters = TestParameters.WithoutDrag() with { DragCoefficient = 0.5 };
        var landing = Engine.Run(parameters).Points[^1];

        double landingAngle = Math.Atan2(-landing.VelocityY, landing.VelocityX) * 180.0 / Math.PI;
        Assert.True(landingAngle > parameters.AngleDegrees);
    }

    [Fact]
    public void Run_StopsAtMaxTime_WhenBodyDoesNotLand()
    {
        var parameters = new ProjectileParameters(1.0, 2.0, 0.0, 0.0, InitialY: 1000.0, TimeStep: 0.01, MaxTime: 10.0);
        var result = Engine.Run(parameters);

        Assert.False(result.Landed);
        Assert.Equal(10.0, result.FlightTime, 9);
        Assert.Equal(-9.81 * 0.5, result.Points[^1].VelocityY, 1e-4);
    }

    [Fact]
    public void Run_FromGroundWithoutUpwardVelocity_LandsImmediately()
    {
        var result = Engine.Run(new ProjectileParameters(1.0, 0.5, 0.0, 0.0));

        Assert.True(result.Landed);
        Assert.Single(result.Points);
        Assert.Equal(0.0, result.Range, 12);
    }

    [Fact]
    public void Run_RejectsInvalidParameters()
    {
        var parameters = TestParameters.WithDrag() with { TimeStep = -0.1 };

        Assert.Throws<ArgumentException>(() => Engine.Run(parameters));
    }

    [Fact]
    public void Run_ReportsSolverName()
    {
        Assert.Equal(new RungeKutta4Solver().Name, Engine.Run(TestParameters.WithDrag()).SolverName);
    }
}
