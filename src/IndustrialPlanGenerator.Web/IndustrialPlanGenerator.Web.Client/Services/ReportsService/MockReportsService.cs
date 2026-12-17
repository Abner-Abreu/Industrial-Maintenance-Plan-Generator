using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Web.Client.Services.ReportsService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.ReportsService;

/// <summary>
/// In-memory <see cref="IReportsService"/> used while working on the reports page.
/// Line "Pintura" has no data; line "Fundición" simulates a line without access.
/// </summary>
public sealed class MockReportsService : IReportsService
{
    private sealed record MockTask(Guid Id, Guid LineId, string Description, Criticality Criticality, string System);
    private sealed record MockOperator(Guid Id, Guid LineId, string Name, int Shift, bool Requested);
    private sealed record MockPlan(Guid Id, Guid LineId, DateOnly Date, string Creator, bool CriteriaMet, MockTask[] Tasks);
    private sealed record Execution(Guid PlanId, MockTask Task, Guid OperatorId, bool Completed);

    private static readonly Guid Assembly = _id(1), Packing = _id(2), Painting = _id(3), Foundry = _id(4);
    private static readonly Guid[] Shifts = [_id(10), _id(11)];
    private static readonly string[] ShiftNames = ["Mañana", "Tarde"];

    private readonly List<LineSummaryDto> _lines =
    [
        new(Assembly, "Ensamblaje", "Montaje de piezas", 3),
        new(Packing, "Envasado", "Llenado y sellado", 3),
        new(Painting, "Pintura", "Recubrimiento", 0),
        new(Foundry, "Fundición", "Moldeo de metal", 2)
    ];

    private readonly List<MockTask> _tasks = [];
    private readonly List<MockOperator> _operators = [];
    private readonly List<MockPlan> _plans = [];
    private readonly List<Execution> _executions = [];

    public MockReportsService()
    {
        Seed(Assembly, 100, ["Cinta transportadora", "Brazo robótico", "Compresor"]);
        Seed(Packing, 200, ["Llenadora", "Selladora", "Etiquetadora"]);
    }

    public Task<IReadOnlyList<LineSummaryDto>> LoadLinesAsync(CancellationToken ct = default)
        => Reply<LineSummaryDto>(_lines, ct);

    public Task<IReadOnlyList<PlanReportModel>> LoadLinePlansAsync(Guid lineId, CancellationToken ct = default)
    {
        CheckAccess(lineId);
        return Reply(PlansOf(lineId).Select((p, i) =>
            new PlanReportModel(p.Id, p.Date, p.Creator, 0.5 - i * 0.1, 0.3, 0.2 + i * 0.1)), ct);
    }

    public Task<IReadOnlyList<ExecutedTaskModel>> LoadMostExecutedTasksAsync(
        Guid lineId, int top = 10, CancellationToken ct = default)
    {
        CheckAccess(lineId);
        return Reply(ExecutionsOf(lineId)
            .GroupBy(e => e.Task)
            .OrderByDescending(g => g.Count())
            .Take(top)
            .Select(g => new ExecutedTaskModel(
                g.Key.Id, g.Key.Description, g.Key.Criticality, g.Key.System, g.Count())), ct);
    }

    public Task<IReadOnlyList<OperatorPerformanceModel>> LoadOperatorPerformanceAsync(
        Guid lineId, Guid planId, CancellationToken ct = default)
    {
        CheckAccess(lineId);
        // The real backend answers 401 for an unknown plan.
        if (!PlansOf(lineId).Any(p => p.Id == planId))
            throw new UnauthorizedAccessException("Plan not found.");

        return Reply(_executions
            .Where(e => e.PlanId == planId)
            .GroupBy(e => e.OperatorId)
            .Select(g => new OperatorPerformanceModel(
                g.Key, OperatorName(g.Key), Compliance(g), ByCriticality(g))), ct);
    }

    public Task<IReadOnlyList<LinePlanComparisonModel>> LoadPlanComparisonAsync(
        IReadOnlyList<Guid> lineIds, CancellationToken ct = default)
    {
        foreach (var id in lineIds) CheckAccess(id);
        return Reply(lineIds.Select(id => new LinePlanComparisonModel(id, LineName(id), Compare(id))), ct);
    }

    public Task<IReadOnlyList<LineCorrelationModel>> LoadCriticalityCorrelationAsync(
        IReadOnlyList<Guid> lineIds, CancellationToken ct = default)
    {
        foreach (var id in lineIds) CheckAccess(id);
        return Reply(lineIds.Select(id =>
            new LineCorrelationModel(id, LineName(id), ByCriticality(ExecutionsOf(id)))), ct);
    }

    public Task<IReadOnlyList<NonComplianceTaskModel>> LoadTopNonComplianceTasksAsync(
        IReadOnlyList<Guid> lineIds, int top = 10, CancellationToken ct = default)
    {
        foreach (var id in lineIds) CheckAccess(id);
        return Reply(lineIds
            .SelectMany(ExecutionsOf)
            .GroupBy(e => e.Task)
            .Select(g => (Task: g.Key, Compliance: Compliance(g)))
            .OrderBy(x => x.Compliance.Rate)
            .ThenByDescending(x => x.Compliance.Executions)
            .Take(top)
            .Select((x, i) => new NonComplianceTaskModel(
                x.Task.Id, x.Task.Description, LineName(x.Task.LineId),
                i % 4 == 3 ? null : "Laura Méndez", // some without technician, as with REP-7
                x.Compliance)), ct);
    }

    public Task<IReadOnlyList<ShiftReinspectionModel>> LoadReinspectionComparisonAsync(
        Guid lineId, CancellationToken ct = default)
    {
        CheckAccess(lineId);
        return Reply(_operators
            .Where(o => o.LineId == lineId)
            .GroupBy(o => o.Shift)
            .Select(shift => new ShiftReinspectionModel(
                Shifts[shift.Key],
                ShiftNames[shift.Key],
                100.0 * shift.Count(o => o.Requested) / shift.Count(),
                Compliance(_executions.Where(e => shift.Any(o => o.Id == e.OperatorId))),
                shift.Where(o => o.Requested)
                    .Select(o => new OperatorComplianceModel(
                        o.Id, o.Name, Compliance(_executions.Where(e => e.OperatorId == o.Id))))
                    .ToList())), ct);
    }

    private void Seed(Guid lineId, int offset, string[] systems)
    {
        var random = new Random(offset); // fixed seed: same data on every run

        var tasks = Enumerable.Range(0, 12).Select(i => new MockTask(
            _id(offset + i), lineId,
            $"{new[] { "Inspeccionar", "Lubricar", "Calibrar", "Reemplazar" }[i % 4]} {systems[i % 3].ToLower()}",
            (Criticality)(i % 3 == 0 ? 2 : random.Next(3)),
            systems[i % 3])).ToArray();
        _tasks.AddRange(tasks);

        string[] names = ["Ana Pérez", "Luis Gómez", "Marta Díaz", "Usuario no disponible"];
        var operators = names.Select((name, i) =>
            new MockOperator(_id(offset + 50 + i), lineId, name, i / 2, i % 2 == 0)).ToArray();
        _operators.AddRange(operators);

        MockPlan[] plans =
        [
            new(_id(offset + 80), lineId, new DateOnly(2026, 10, 5), "Laura Méndez", true, tasks[..9]),
            new(_id(offset + 81), lineId, new DateOnly(2026, 11, 12), "Carlos Ruiz", false, tasks[3..])
        ];
        _plans.AddRange(plans);

        foreach (var plan in plans)
            foreach (var task in plan.Tasks)
                for (var n = random.Next(1, 6); n > 0; n--)
                    _executions.Add(new Execution(
                        plan.Id, task, operators[random.Next(operators.Length)].Id,
                        random.NextDouble() > 0.15 + 0.1 * (int)task.Criticality));
    }

    private List<PlanComparisonModel> Compare(Guid lineId)
    {
        var used = new Dictionary<string, int>();

        return PlansOf(lineId).Select(plan =>
        {
            var systems = plan.Tasks.GroupBy(t => t.System)
                .OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
                .Select(g => g.Key).ToList();
            var label = string.Join(", ", systems.Take(2))
                        + (systems.Count > 2 ? $" (+{systems.Count - 2})" : "");
            used[label] = used.GetValueOrDefault(label) + 1;
            if (used[label] > 1) label += $" #{used[label]}";

            // Line "Envasado" simulates plans that could not be matched with REP-1.
            var matched = lineId != Packing;

            return new PlanComparisonModel(
                label,
                matched ? plan.Id : null,
                matched ? plan.Date : null,
                matched ? plan.Creator : null,
                plan.CriteriaMet,
                plan.Tasks.GroupBy(t => (t.System, t.Criticality))
                    .Select(g => new DistributionModel(g.Key.System, g.Key.Criticality, g.Count()))
                    .ToList());
        }).ToList();
    }

    private IEnumerable<MockPlan> PlansOf(Guid lineId) => _plans.Where(p => p.LineId == lineId);

    private IEnumerable<Execution> ExecutionsOf(Guid lineId) => _executions.Where(e => e.Task.LineId == lineId);

    private string LineName(Guid id) => _lines.FirstOrDefault(l => l.Id == id)?.Name ?? "Línea no disponible";

    private string OperatorName(Guid id) => _operators.First(o => o.Id == id).Name;

    private static ComplianceModel Compliance(IEnumerable<Execution> executions)
    {
        var list = executions.ToList();
        return new ComplianceModel(list.Count, list.Count(e => e.Completed));
    }

    private static List<CriticalityComplianceModel> ByCriticality(IEnumerable<Execution> executions)
    {
        var list = executions.ToList();
        return Enum.GetValues<Criticality>()
            .Select(c => new CriticalityComplianceModel(c, Compliance(list.Where(e => e.Task.Criticality == c))))
            .ToList();
    }

    private static void CheckAccess(Guid lineId)
    {
        if (lineId == Foundry)
            throw new UnauthorizedAccessException("No access to this line.");
    }

    // The delay lets the page show its loading state.
    private static async Task<IReadOnlyList<T>> Reply<T>(IEnumerable<T> data, CancellationToken ct)
    {
        await Task.Delay(400, ct);
        return data.ToList();
    }

    private static Guid _id(int n) => new($"00000000-0000-0000-0000-{n:D12}");
}