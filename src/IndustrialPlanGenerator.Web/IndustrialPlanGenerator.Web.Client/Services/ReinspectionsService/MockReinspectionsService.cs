using System.Net;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Reinspection;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Services.ReInspectionsService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.ReInspectionsService;

/// <summary>
/// In-memory implementation of <see cref="IReInspectionsService"/> used to develop the page
/// while the HTTP service is not available. Changes live as long as the instance.
/// </summary>
/// <remarks>
/// Roles are not simulated: every method answers, so role-based visibility is up to the page.
/// The current user is <see cref="CurrentOperatorId"/> when requesting a reinspection and
/// <see cref="CurrentTechnicianId"/> when recording a result.
/// </remarks>
public sealed class MockReInspectionsService : IReInspectionsService
{
    /// <summary>Operator that owns the executions offered for new requests.</summary>
    public static readonly Guid CurrentOperatorId = Id(101);

    /// <summary>Technician that records results. Recording is rejected where they are the support.</summary>
    public static readonly Guid CurrentTechnicianId = Id(201);

    private static readonly LineSummaryDto Packaging = new(Id(1), "Packaging line", "Bottling and packing", 4);
    private static readonly LineSummaryDto Assembly = new(Id(2), "Assembly line", "Component assembly", 6);

    private static readonly IReadOnlyList<LineSummaryDto> Lines = [Packaging, Assembly];

    private static readonly IReadOnlyList<(Guid LineId, LineTechnicianDto Technician)> Technicians =
    [
        (Packaging.Id, new(CurrentTechnicianId, "Laura Perez", "Mechanical", "Validate")),
        (Packaging.Id, new(Id(202), "Carlos Diaz", "Electrical", "Generate")),
        (Assembly.Id, new(CurrentTechnicianId, "Laura Perez", "Mechanical", "Generate")),
        (Assembly.Id, new(Id(203), "Marta Gomez", "Automation", "Validate"))
    ];

    private static readonly IReadOnlyList<(Guid LineId, UserSummaryDto User)> Operators =
    [
        (Packaging.Id, new(CurrentOperatorId, "Juan Rodriguez", "Operator")),
        (Assembly.Id, new(CurrentOperatorId, "Juan Rodriguez", "Operator")),
        (Assembly.Id, new(Id(102), "Ana Suarez", "Operator"))
    ];

    private static readonly IReadOnlyList<MockExecution> Executions =
    [
        Execution(1, Packaging, false, "Lubricate conveyor bearings", Criticality.Medium, "Lubricant was not available."),
        Execution(2, Packaging, false, "Calibrate filling nozzle", Criticality.High, "Volume is still out of range."),
        Execution(3, Packaging, true, "Clean optical sensors", Criticality.Low, null),
        Execution(4, Assembly, false, "Replace worn drive belt", Criticality.High, null),
        Execution(5, Assembly, true, "Check pneumatic pressure", Criticality.Medium, null)
    ];

    private readonly TimeSpan _delay;
    private readonly List<MockReinspection> _reinspections;

    /// <param name="delay">Simulated latency; 300 ms by default.</param>
    public MockReInspectionsService(TimeSpan? delay = null)
    {
        _delay = delay ?? TimeSpan.FromMilliseconds(300);
        _reinspections =
        [
            Seed(1, Executions[0], CurrentOperatorId, "Please verify after restocking.",
                null, new(2026, 12, 14), ReinspectionStatus.Pending, null),
            Seed(2, Executions[1], CurrentOperatorId, "The nozzle keeps overfilling.",
                Id(202), new(2026, 12, 10), ReinspectionStatus.InProgress, null),
            Seed(3, Executions[3], Id(102), "Belt still makes noise.",
                CurrentTechnicianId, new(2026, 12, 7), ReinspectionStatus.Pending, null),
            Seed(4, Executions[3], CurrentOperatorId, "Check belt tension.",
                Id(203), new(2026, 11, 30), ReinspectionStatus.Completed, "Belt tension adjusted."),
        ];

        // Item with unresolved texts, so the page can handle the fallbacks.
        var unresolved = Seed(5, Executions[0], CurrentOperatorId, "Old request.",
            null, new(2026, 11, 2), ReinspectionStatus.Completed, "No issues found.");
        _reinspections.Add(unresolved with
        {
            Item = unresolved.Item with { TaskDescription = null, LineId = null, LineName = null }
        });
    }

    public async Task<IReadOnlyList<ReinspectionItem>> LoadReinspectionsAsync(
        ReinspectionFilterDto? filter = null, CancellationToken ct = default)
    {
        await Task.Delay(_delay, ct);

        return _reinspections
            .Where(r => filter?.Status is null || r.Item.Status == filter.Status)
            .Where(r => filter?.LineId is null || r.LineId == filter.LineId)
            .Where(r => filter?.OperatorId is null || r.OperatorId == filter.OperatorId)
            .Where(r => filter?.TechId is null || r.Item.SupportTechnicianId == filter.TechId)
            .Select(r => r.Item)
            .OrderByDescending(item => item.Date)
            .ToList();
    }

    public async Task<ReinspectionItem> LoadReinspectionAsync(
        Guid reinspectionId, CancellationToken ct = default)
    {
        await Task.Delay(_delay, ct);
        return _reinspections[IndexOf(reinspectionId)].Item;
    }

    public async Task<IReadOnlyList<LineSummaryDto>> LoadLinesAsync(CancellationToken ct = default)
    {
        await Task.Delay(_delay, ct);
        return Lines;
    }

    public async Task<IReadOnlyList<ExecutionOption>> LoadReinspectableExecutionsAsync(
        Guid lineId, CancellationToken ct = default)
    {
        await Task.Delay(_delay, ct);

        return Executions
            .Where(e => e.Line.Id == lineId && !e.Compliance)
            .Select(e => e.Option)
            .ToList();
    }

    public async Task<IReadOnlyList<LineTechnicianDto>> LoadLineTechniciansAsync(
        Guid lineId, CancellationToken ct = default)
    {
        await Task.Delay(_delay, ct);

        if (Lines.All(l => l.Id != lineId))
        {
            throw Error(HttpStatusCode.NotFound, "Line not found.");
        }

        return Technicians.Where(t => t.LineId == lineId).Select(t => t.Technician).ToList();
    }

    public async Task<IReadOnlyList<UserSummaryDto>> LoadOperatorsAsync(
        Guid? lineId = null, CancellationToken ct = default)
    {
        await Task.Delay(_delay, ct);

        return Operators
            .Where(o => lineId is null || o.LineId == lineId)
            .Select(o => o.User)
            .DistinctBy(u => u.Id)
            .ToList();
    }

    public async Task<ReinspectionItem> CreateReinspectionAsync(
        ReinspectionCreateDto request, CancellationToken ct = default)
    {
        await Task.Delay(_delay, ct);

        var execution = Executions.FirstOrDefault(e =>
                e.Option.ExecutionId == request.execution.executionId &&
                e.Option.TaskId == request.execution.taskId)
            ?? throw Error(HttpStatusCode.NotFound, "Execution or task not found.");

        if (execution.Compliance)
        {
            throw Error(HttpStatusCode.UnprocessableEntity, "The execution is compliant.");
        }

        if (request.techId is not null &&
            !Technicians.Any(t => t.LineId == execution.Line.Id && t.Technician.Id == request.techId))
        {
            throw Error(HttpStatusCode.UnprocessableEntity, "The technician is not authorized on the line.");
        }

        var created = NewReinspection(
            Guid.NewGuid(), execution, CurrentOperatorId, request.execution.comments,
            request.techId, DateOnly.FromDateTime(DateTime.Today), ReinspectionStatus.Pending, null);
        _reinspections.Add(created);

        return created.Item;
    }

    /// <remarks>
    /// Backend gap: this operation is required, but the API does not implement it yet
    /// (reported to the backend owner). The behavior here, moving only forward,
    /// is an assumption to be checked against the endpoint once it exists.
    /// </remarks>
    public async Task UpdateStatusAsync(
        Guid reinspectionId, ReinspectionStatus status, CancellationToken ct = default)
    {
        await Task.Delay(_delay, ct);

        var index = IndexOf(reinspectionId);
        var current = _reinspections[index];

        if (status <= current.Item.Status)
        {
            throw Error(HttpStatusCode.UnprocessableEntity, "The status can only move forward.");
        }

        _reinspections[index] = current with { Item = current.Item with { Status = status } };
    }

    public async Task RecordResultAsync(
        Guid reinspectionId, ReinspectionResultDto result, CancellationToken ct = default)
    {
        await Task.Delay(_delay, ct);

        var index = IndexOf(reinspectionId);
        var current = _reinspections[index];

        if (current.Item.SupportTechnicianId == CurrentTechnicianId)
        {
            throw Error(HttpStatusCode.Unauthorized, "The support technician cannot record the result.");
        }

        _reinspections[index] = current with
        {
            Item = current.Item with
            {
                Status = ReinspectionStatus.Completed,
                ManualResult = result.ManualResult
            }
        };
    }

    private int IndexOf(Guid reinspectionId)
    {
        var index = _reinspections.FindIndex(r => r.Item.Id == reinspectionId);
        return index >= 0 ? index : throw Error(HttpStatusCode.NotFound, "Reinspection not found.");
    }

    private static HttpRequestException Error(HttpStatusCode status, string message) =>
        new(message, null, status);

    private static Guid Id(int number) => new($"00000000-0000-0000-0000-{number:D12}");

    private static MockExecution Execution(
        int number, LineSummaryDto line, bool compliance, string description,
        Criticality criticality, string? comments) =>
        new(line, compliance, new ExecutionOption(
            Id(300 + number), Id(400 + number), description, criticality,
            Id(500 + line.SystemCount), new DateOnly(2026, 12, 1), comments));

    private static MockReinspection Seed(
        int number, MockExecution execution, Guid operatorId, string comments, Guid? technicianId,
        DateOnly date, ReinspectionStatus status, string? manualResult) =>
        NewReinspection(
            Id(600 + number), execution, operatorId, comments, technicianId, date, status, manualResult);

    private static MockReinspection NewReinspection(
        Guid id, MockExecution execution, Guid operatorId, string comments, Guid? technicianId,
        DateOnly date, ReinspectionStatus status, string? manualResult)
    {
        var technicianName = Technicians
            .FirstOrDefault(t => t.Technician.Id == technicianId).Technician?.Name;

        var item = new ReinspectionItem(
            id, execution.Option.ExecutionId, execution.Option.TaskId, execution.Option.TaskDescription,
            execution.Line.Id, execution.Line.Name, comments, technicianId, technicianName,
            date, status, manualResult);

        return new MockReinspection(item, execution.Line.Id, operatorId);
    }

    private sealed record MockExecution(LineSummaryDto Line, bool Compliance, ExecutionOption Option);

    // LineId and OperatorId are kept apart from the item so that the filters work like the server's.
    private sealed record MockReinspection(ReinspectionItem Item, Guid LineId, Guid OperatorId);
}