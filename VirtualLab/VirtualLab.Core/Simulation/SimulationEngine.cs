using VirtualLab.Core.Models;
using VirtualLab.Core.Physics;
using VirtualLab.Core.Solvers;

namespace VirtualLab.Core.Simulation;

/// <summary>
/// Сценарий расчёта: строит модель по параметрам, интегрирует систему выбранным методом
/// от t = 0 до приземления (y = 0) или до предельного времени и сравнивает результат
/// с точным решением.
/// </summary>
public sealed class SimulationEngine
{
    private const int LandingIterations = 4;

    private readonly ISolver _solver;

    public SimulationEngine(ISolver solver)
    {
        _solver = solver ?? throw new ArgumentNullException(nameof(solver));
    }

    /// <summary>Численный метод, которым выполняется расчёт.</summary>
    public ISolver Solver => _solver;

    /// <summary>Выполняет расчёт траектории.</summary>
    /// <exception cref="ArgumentException">Параметры не прошли проверку <see cref="ProjectileParameters.Validate"/>.</exception>
    public SimulationResult Run(ProjectileParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var errors = parameters.Validate();
        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join(" ", errors), nameof(parameters));
        }

        var model = new LinearDragProjectileModel(parameters);
        var exact = new AnalyticalProjectileSolution(parameters);

        double dt = parameters.TimeStep;
        int stepCount = (int)Math.Ceiling(parameters.MaxTime / dt);

        double time = 0.0;
        double[] state = model.GetInitialState();
        var points = new List<SimulationPoint> { ToPoint(time, state) };
        bool landed = false;

        for (int i = 1; i <= stepCount; i++)
        {
            // Время считается как i·Δt, а не накоплением, чтобы не копить ошибку округления.
            double nextTime = i == stepCount ? parameters.MaxTime : i * dt;
            double step = nextTime - time;
            if (step <= 0.0)
            {
                break;
            }

            double[] next = _solver.Step(model, time, state, step);
            EnsureFinite(next, nextTime);

            double y = state[LinearDragProjectileModel.IndexY];
            double nextY = next[LinearDragProjectileModel.IndexY];

            if (nextY <= 0.0 && nextY < y)
            {
                landed = true;
                if (y > 0.0)
                {
                    points.Add(FindLanding(model, time, state, step, next));
                }

                break;
            }

            time = nextTime;
            state = next;
            points.Add(ToPoint(time, state));
        }

        var exactPoints = new List<SimulationPoint>(points.Count);
        double maxError = 0.0;
        double maxHeight = double.NegativeInfinity;

        foreach (var point in points)
        {
            var reference = exact.At(point.Time);
            exactPoints.Add(reference);

            double dx = point.X - reference.X;
            double dy = point.Y - reference.Y;
            maxError = Math.Max(maxError, Math.Sqrt(dx * dx + dy * dy));
            maxHeight = Math.Max(maxHeight, point.Y);
        }

        var last = points[^1];

        return new SimulationResult(
            parameters,
            _solver.Name,
            points,
            exactPoints,
            landed,
            FlightTime: last.Time,
            Range: last.X - parameters.InitialX,
            MaxHeight: maxHeight,
            MaxPositionError: maxError);
    }

    /// <summary>
    /// Уточняет момент приземления внутри последнего шага: начальная оценка — линейная
    /// интерполяция y, затем несколько итераций Ньютона h ← h − y(h)/vᵧ(h),
    /// каждая из которых — один шаг того же метода из начала интервала.
    /// </summary>
    private SimulationPoint FindLanding(IPhysicsModel model, double time, double[] state, double step, double[] next)
    {
        double y0 = state[LinearDragProjectileModel.IndexY];
        double y1 = next[LinearDragProjectileModel.IndexY];

        double h = step * y0 / (y0 - y1);
        double[] landing = _solver.Step(model, time, state, h);

        for (int iteration = 0; iteration < LandingIterations; iteration++)
        {
            double vy = landing[LinearDragProjectileModel.IndexVelocityY];
            if (vy >= 0.0)
            {
                break;
            }

            double refined = h - landing[LinearDragProjectileModel.IndexY] / vy;
            if (!(refined > 0.0 && refined <= step))
            {
                break;
            }

            h = refined;
            landing = _solver.Step(model, time, state, h);
        }

        EnsureFinite(landing, time + h);
        return ToPoint(time + h, landing);
    }

    private static SimulationPoint ToPoint(double time, IReadOnlyList<double> state) =>
        new(
            time,
            state[LinearDragProjectileModel.IndexX],
            state[LinearDragProjectileModel.IndexY],
            state[LinearDragProjectileModel.IndexVelocityX],
            state[LinearDragProjectileModel.IndexVelocityY]);

    private static void EnsureFinite(IReadOnlyList<double> state, double time)
    {
        foreach (double value in state)
        {
            if (!double.IsFinite(value))
            {
                throw new InvalidOperationException($"Расчёт стал численно неустойчивым при t = {time:G6} с. Уменьшите шаг Δt.");
            }
        }
    }
}
