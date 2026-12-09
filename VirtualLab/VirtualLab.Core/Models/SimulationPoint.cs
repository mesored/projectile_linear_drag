namespace VirtualLab.Core.Models;

/// <summary>
/// Состояние тела в момент времени: координаты и составляющие скорости.
/// </summary>
/// <param name="Time">Время t, с.</param>
/// <param name="X">Координата x, м.</param>
/// <param name="Y">Высота y, м.</param>
/// <param name="VelocityX">Составляющая скорости vₓ, м/с.</param>
/// <param name="VelocityY">Составляющая скорости vᵧ, м/с.</param>
public sealed record SimulationPoint(double Time, double X, double Y, double VelocityX, double VelocityY)
{
    /// <summary>Модуль скорости |v|, м/с.</summary>
    public double Speed => Math.Sqrt(VelocityX * VelocityX + VelocityY * VelocityY);
}
