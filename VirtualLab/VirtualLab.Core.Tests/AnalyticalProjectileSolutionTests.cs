using VirtualLab.Core.Models;
using VirtualLab.Core.Physics;

namespace VirtualLab.Core.Tests;

public class AnalyticalProjectileSolutionTests
{
    [Fact]
    public void At_Zero_ReturnsInitialState()
    {
        var parameters = TestParameters.WithDrag() with { InitialX = 1.0, InitialY = 2.0 };
        var point = new AnalyticalProjectileSolution(parameters).At(0.0);

        Assert.Equal(1.0, point.X, 12);
        Assert.Equal(2.0, point.Y, 12);
        Assert.Equal(parameters.InitialVelocityX, point.VelocityX, 12);
        Assert.Equal(parameters.InitialVelocityY, point.VelocityY, 12);
    }

    [Fact]
    public void At_MatchesHandCalculation()
    {
        // τ = 2 с, vx0 = 10 м/с: x(2) = vx0·τ·(1 − e^(−1)) = 20·(1 − 1/e) ≈ 12.6424 м.
        var parameters = new ProjectileParameters(1.0, 0.5, 10.0 * Math.Sqrt(2.0), 45.0);
        var point = new AnalyticalProjectileSolution(parameters).At(2.0);

        double expectedX = 20.0 * (1.0 - Math.Exp(-1.0));
        double expectedY = 2.0 * (10.0 + 9.81 * 2.0) * (1.0 - Math.Exp(-1.0)) - 9.81 * 2.0 * 2.0;
        Assert.Equal(expectedX, point.X, 9);
        Assert.Equal(expectedY, point.Y, 9);
        Assert.Equal(10.0 * Math.Exp(-1.0), point.VelocityX, 9);
    }

    [Fact]
    public void WithoutDrag_IsParabola()
    {
        var parameters = TestParameters.WithoutDrag();
        var point = new AnalyticalProjectileSolution(parameters).At(1.0);

        Assert.Equal(parameters.InitialVelocityX, point.X, 12);
        Assert.Equal(parameters.InitialVelocityY - 9.81 / 2.0, point.Y, 12);
        Assert.Equal(parameters.InitialVelocityY - 9.81, point.VelocityY, 12);
    }

    [Fact]
    public void VeryLargeTau_ApproachesParabolaWithoutLossOfPrecision()
    {
        // k = 1e-9 кг/с → τ = 1e9 с: проверка ветки разложения в ряд.
        var parameters = TestParameters.WithoutDrag() with { DragCoefficient = 1e-9 };
        var point = new AnalyticalProjectileSolution(parameters).At(1.0);

        Assert.Equal(parameters.InitialVelocityX, point.X, 1e-6);
        Assert.Equal(parameters.InitialVelocityY - 9.81 / 2.0, point.Y, 1e-6);
    }

    [Fact]
    public void VerticalVelocity_TendsToTerminalVelocity()
    {
        // vᵧ → −g·τ при t ≫ τ.
        var parameters = new ProjectileParameters(1.0, 2.0, 0.0, 0.0, InitialY: 1000.0);
        var point = new AnalyticalProjectileSolution(parameters).At(20.0);

        Assert.Equal(-9.81 * 0.5, point.VelocityY, 1e-6);
    }

    [Fact]
    public void At_RejectsNegativeTime()
    {
        var solution = new AnalyticalProjectileSolution(TestParameters.WithDrag());

        Assert.Throws<ArgumentOutOfRangeException>(() => solution.At(-1.0));
    }
}
