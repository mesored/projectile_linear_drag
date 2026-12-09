namespace VirtualLab.Core.Models;

/// <summary>
/// Результат расчёта траектории.
/// </summary>
/// <param name="Parameters">Исходные параметры расчёта.</param>
/// <param name="SolverName">Название численного метода.</param>
/// <param name="Points">Траектория, полученная численным методом.</param>
/// <param name="ExactPoints">Точное решение в те же моменты времени.</param>
/// <param name="Landed">true — тело вернулось на уровень y = 0 до окончания времени моделирования.</param>
/// <param name="FlightTime">Время полёта (или время моделирования, если тело не приземлилось), с.</param>
/// <param name="Range">Дальность полёта x − x₀ в последней точке, м.</param>
/// <param name="MaxHeight">Наибольшая высота y на траектории, м.</param>
/// <param name="MaxPositionError">Наибольшее расхождение положения численного и точного решений, м.</param>
public sealed record SimulationResult(
    ProjectileParameters Parameters,
    string SolverName,
    IReadOnlyList<SimulationPoint> Points,
    IReadOnlyList<SimulationPoint> ExactPoints,
    bool Landed,
    double FlightTime,
    double Range,
    double MaxHeight,
    double MaxPositionError);
