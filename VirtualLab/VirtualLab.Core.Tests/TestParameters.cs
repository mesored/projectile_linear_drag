using VirtualLab.Core.Models;

namespace VirtualLab.Core.Tests;

/// <summary>Наборы параметров, общие для тестов.</summary>
internal static class TestParameters
{
    /// <summary>m = 1 кг, k = 0.5 кг/с (τ = 2 с), v₀ = 20 м/с, α = 45°, g = 9.81 м/с².</summary>
    public static ProjectileParameters WithDrag(double timeStep = 0.01) =>
        new(Mass: 1.0, DragCoefficient: 0.5, InitialSpeed: 20.0, AngleDegrees: 45.0, TimeStep: timeStep);

    /// <summary>Те же условия без сопротивления (k = 0, τ = ∞), v₀ = 10 м/с.</summary>
    public static ProjectileParameters WithoutDrag(double initialSpeed = 10.0, double timeStep = 0.001) =>
        new(Mass: 1.0, DragCoefficient: 0.0, InitialSpeed: initialSpeed, AngleDegrees: 45.0, TimeStep: timeStep);
}
