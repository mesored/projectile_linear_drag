using VirtualLab.Core.Models;
using VirtualLab.Core.Physics;

namespace VirtualLab.Core.Tests;

public class LinearDragProjectileModelTests
{
    [Fact]
    public void InitialState_ContainsPositionAndVelocityComponents()
    {
        var parameters = new ProjectileParameters(1.0, 0.5, 10.0, 30.0, InitialX: 2.0, InitialY: 3.0);
        var model = new LinearDragProjectileModel(parameters);

        double[] state = model.GetInitialState();

        Assert.Equal(4, state.Length);
        Assert.Equal(2.0, state[0], 12);
        Assert.Equal(3.0, state[1], 12);
        Assert.Equal(parameters.InitialVelocityX, state[2], 12);
        Assert.Equal(parameters.InitialVelocityY, state[3], 12);
    }

    [Fact]
    public void GetDerivatives_MatchesEquationsWithLinearDrag()
    {
        // τ = 2 с: dvx/dt = −vx/τ, dvy/dt = −g − vy/τ.
        var model = new LinearDragProjectileModel(TestParameters.WithDrag());

        double[] derivatives = model.GetDerivatives(0.0, [5.0, 7.0, 4.0, -6.0]);

        Assert.Equal(4.0, derivatives[0], 12);
        Assert.Equal(-6.0, derivatives[1], 12);
        Assert.Equal(-2.0, derivatives[2], 12);
        Assert.Equal(-9.81 + 3.0, derivatives[3], 12);
    }

    [Fact]
    public void GetDerivatives_WithoutDrag_GivesFreeFall()
    {
        var model = new LinearDragProjectileModel(TestParameters.WithoutDrag());

        double[] derivatives = model.GetDerivatives(0.0, [0.0, 1.0, 4.0, 3.0]);

        Assert.Equal(0.0, derivatives[2], 12);
        Assert.Equal(-9.81, derivatives[3], 12);
    }

    [Fact]
    public void GetDerivatives_RejectsWrongStateSize()
    {
        var model = new LinearDragProjectileModel(TestParameters.WithDrag());

        Assert.Throws<ArgumentException>(() => model.GetDerivatives(0.0, [1.0, 2.0]));
    }

    [Fact]
    public void Constructor_RejectsInvalidParameters()
    {
        var parameters = TestParameters.WithDrag() with { Mass = -1.0 };

        Assert.Throws<ArgumentException>(() => new LinearDragProjectileModel(parameters));
    }
}
