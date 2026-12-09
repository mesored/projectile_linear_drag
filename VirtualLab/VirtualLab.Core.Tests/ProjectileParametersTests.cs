using VirtualLab.Core.Models;

namespace VirtualLab.Core.Tests;

public class ProjectileParametersTests
{
    [Fact]
    public void Tau_IsMassDividedByDragCoefficient()
    {
        var parameters = TestParameters.WithDrag();

        Assert.Equal(2.0, parameters.Tau, 12);
    }

    [Fact]
    public void Tau_IsInfinite_WhenThereIsNoDrag()
    {
        Assert.True(double.IsPositiveInfinity(TestParameters.WithoutDrag().Tau));
    }

    [Fact]
    public void InitialVelocity_IsSplitByAngle()
    {
        var parameters = new ProjectileParameters(1.0, 0.5, 10.0, 30.0);

        Assert.Equal(10.0 * Math.Sqrt(3.0) / 2.0, parameters.InitialVelocityX, 12);
        Assert.Equal(5.0, parameters.InitialVelocityY, 12);
    }

    [Fact]
    public void StokesDragCoefficient_Is6PiMuR()
    {
        double k = ProjectileParameters.StokesDragCoefficient(viscosity: 1.5, radius: 0.02);

        Assert.Equal(6.0 * Math.PI * 1.5 * 0.02, k, 12);
    }

    [Theory]
    [InlineData(-1.0, 0.1)]
    [InlineData(1.0, 0.0)]
    [InlineData(double.NaN, 0.1)]
    public void StokesDragCoefficient_RejectsInvalidArguments(double viscosity, double radius)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProjectileParameters.StokesDragCoefficient(viscosity, radius));
    }

    [Fact]
    public void Validate_ReturnsNoErrors_ForCorrectParameters()
    {
        Assert.Empty(TestParameters.WithDrag().Validate());
        Assert.Empty(TestParameters.WithoutDrag().Validate());
    }

    [Theory]
    [InlineData(0.0, 0.5, 20.0, 45.0, 0.0, 9.81, 0.01, 10.0)]
    [InlineData(1.0, -0.5, 20.0, 45.0, 0.0, 9.81, 0.01, 10.0)]
    [InlineData(1.0, 0.5, -1.0, 45.0, 0.0, 9.81, 0.01, 10.0)]
    [InlineData(1.0, 0.5, 20.0, 120.0, 0.0, 9.81, 0.01, 10.0)]
    [InlineData(1.0, 0.5, 20.0, 45.0, -5.0, 9.81, 0.01, 10.0)]
    [InlineData(1.0, 0.5, 20.0, 45.0, 0.0, 0.0, 0.01, 10.0)]
    [InlineData(1.0, 0.5, 20.0, 45.0, 0.0, 9.81, 0.0, 10.0)]
    [InlineData(1.0, 0.5, 20.0, 45.0, 0.0, 9.81, 0.01, -1.0)]
    [InlineData(1.0, 0.5, 20.0, 45.0, 0.0, 9.81, 20.0, 10.0)]
    [InlineData(1.0, 0.5, 20.0, 45.0, 0.0, 9.81, 0.00001, 10.0)]
    [InlineData(double.NaN, 0.5, 20.0, 45.0, 0.0, 9.81, 0.01, 10.0)]
    [InlineData(1.0, double.PositiveInfinity, 20.0, 45.0, 0.0, 9.81, 0.01, 10.0)]
    public void Validate_ReportsInvalidParameters(
        double mass, double drag, double speed, double angle, double y0, double gravity, double step, double maxTime)
    {
        var parameters = new ProjectileParameters(mass, drag, speed, angle, 0.0, y0, gravity, step, maxTime);

        Assert.NotEmpty(parameters.Validate());
    }
}
