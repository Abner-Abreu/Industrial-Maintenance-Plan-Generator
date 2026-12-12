using System.Net;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.PlanAssig;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Services.PlanAssignationsService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.PlanAssignationsService;

/// <summary>
/// In-memory implementation of <see cref="IAssignationsService"/> used while the backend is not ready.
/// Data lives as long as the instance does, so register it as a singleton to keep changes between pages.
/// It follows the same rules and error codes as the real API.
/// </summary>
public sealed class FakeAssignationsService : IAssignationsService
{
    private const int LatencyMs = 300;

    private static readonly Guid LineA = Id(100);
    private static readonly Guid LineB = Id(200);

    // Technicians who created the plans.
    private readonly Dictionary<Guid, UserSummaryDto> _technicians = new()
    {
        [Id(1)] = new(Id(1), "Carlos Perez", "Technician"),
        [Id(2)] = new(Id(2), "Marta Gomez", "Technician")
    };

    // Operators and the line each one belongs to.
    private readonly Dictionary<Guid, (UserSummaryDto User, Guid LineId)> _operators = new()
    {
        [Id(11)] = (new(Id(11), "Luis Fernandez", "Operator"), LineA),
        [Id(12)] = (new(Id(12), "Ana Rodriguez", "Operator"), LineA),
        [Id(13)] = (new(Id(13), "Jorge Diaz", "Operator"), LineA),
        [Id(21)] = (new(Id(21), "Sofia Herrera", "Operator"), LineB),
        [Id(22)] = (new(Id(22), "Pedro Castillo", "Operator"), LineB)
    };

    private readonly List<PlanDto> _plans;

    // Stored as raw ids (like the real API) and resolved to names when read.
    private readonly List<AssignationDto> _assignations;

    public FakeAssignationsService()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        _plans =
        [
            new PlanDto(Id(1001), LineA, Id(1), today.AddDays(-10), PlanStatus.Validated, true),
            new PlanDto(Id(1002), LineA, Id(1), today.AddDays(-5), PlanStatus.Validated, true),
            new PlanDto(Id(1003), LineB, Id(2), today.AddDays(-3), PlanStatus.Validated, true),
            new PlanDto(Id(1004), LineB, Id(2), today.AddDays(-1), PlanStatus.Generated, false),
            new PlanDto(Id(1005), LineA, Id(1), today.AddDays(-20), PlanStatus.Rejected, false)
        ];

        _assignations =
        [
            new(Id(5001), Id(1001), Id(11), today.AddDays(-4)),
            new(Id(5002), Id(1001), Id(12), today.AddDays(-4)),
            new(Id(5003), Id(1003), Id(21), today.AddDays(-2))
        ];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AssignationItem>> LoadAssignationsAsync(
        AssignationFilterDto? filter = null, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        IEnumerable<AssignationDto> query = _assignations;

        if (filter is not null)
        {
            if (filter.id is { } id) query = query.Where(a => a.id == id);
            if (filter.planId is { } planId) query = query.Where(a => a.planId == planId);
            if (filter.operatorId is { } operatorId) query = query.Where(a => a.operatorId == operatorId);
            if (filter.date is { } date) query = query.Where(a => a.date == date);
            if (filter.lineId is { } lineId)
                query = query.Where(a => _plans.Any(p => p.id == a.planId && p.lineId == lineId));
        }

        return query.Select(ToItem).ToList();
    }

    /// <inheritdoc />
    public async Task<PlanViewDto> LoadPlanDetailAsync(Guid planId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        var plan = FindPlan(planId) ?? throw Error(HttpStatusCode.NotFound, "Plan not found.");

        // Enum values are cycled so this works whatever members the enums have.
        var types = Enum.GetValues<MaintenanceType>();
        var criticalities = Enum.GetValues<Criticality>();

        var tasks = Enumerable.Range(1, 4)
            .Select(i => new PlanTasksinOrderDto(
                i,
                new PlanTaskDto(
                    Id(9000 + i),
                    $"Task {i} of the plan",
                    types[i % types.Length],
                    criticalities[i % criticalities.Length],
                    Id(300 + i))))
            .ToList();

        var parameters = new PlanParametersDto(0.5, 0.3, 0.2, tasks.Count, 0.8);

        // Validation is left empty: the assignations page does not use it.
        return new PlanViewDto(plan, parameters, tasks, null);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PlanSummary>> LoadAssignablePlansAsync(CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        return _plans
            .Where(p => p.Status == PlanStatus.Validated)
            .Select(ToSummary)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<UserSummaryDto>> LoadLineOperatorsAsync(
        Guid lineId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        return _operators.Values
            .Where(o => o.LineId == lineId)
            .Select(o => o.User)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<AssignationItem> CreateAssignationAsync(
        AssignationCreateDto request, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        var plan = FindPlan(request.PlanId);
        if (plan is null || !_operators.TryGetValue(request.OperatorId, out var op))
            throw Error(HttpStatusCode.NotFound, "Plan or operator not found.");

        if (plan.Status != PlanStatus.Validated || op.LineId != plan.lineId)
            throw Error(HttpStatusCode.UnprocessableEntity,
                "The plan is not valid or the operator does not belong to its line.");

        if (_assignations.Any(a => a.planId == request.PlanId && a.operatorId == request.OperatorId))
            throw Error(HttpStatusCode.Conflict, "The operator is already assigned to this plan.");

        var created = new AssignationDto(
            Guid.NewGuid(), request.PlanId, request.OperatorId, DateOnly.FromDateTime(DateTime.Today));
        _assignations.Add(created);

        return ToItem(created);
    }

    /// <inheritdoc />
    public async Task CancelAssignationAsync(Guid assignationId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        var removed = _assignations.RemoveAll(a => a.id == assignationId);
        if (removed == 0)
            throw Error(HttpStatusCode.NotFound, "Assignation not found.");
    }

    // Helpers

    private PlanDto? FindPlan(Guid planId) => _plans.FirstOrDefault(p => p.id == planId);

    private PlanSummary ToSummary(PlanDto plan) =>
        new(plan.id, plan.lineId, plan.techId, _technicians[plan.techId].Name, plan.creationDate);

    private AssignationItem ToItem(AssignationDto a) =>
        new(a.id, a.date, a.operatorId, _operators[a.operatorId].User.Name, ToSummary(FindPlan(a.planId)!));

    private static HttpRequestException Error(HttpStatusCode status, string message) =>
        new(message, null, status);

    private static Task SimulateLatencyAsync(CancellationToken ct) => Task.Delay(LatencyMs, ct);

    // Builds readable, stable ids for the fake data.
    private static Guid Id(int n) => Guid.Parse($"00000000-0000-0000-0000-{n:D12}");
}