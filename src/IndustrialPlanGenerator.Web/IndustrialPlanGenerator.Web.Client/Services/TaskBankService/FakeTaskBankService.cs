using System.Net;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.TaskBank;

namespace IndustrialPlanGenerator.Web.Client.Services.TaskBankService;

/// <summary>
/// In-memory implementation of <see cref="ITaskBankService"/> for use while the backend is not ready.
/// </summary>
/// <remarks>
/// Register as a singleton so that changes remain visible. It does not apply role restrictions.
/// </remarks>
public sealed class FakeTaskBankService : ITaskBankService
{
    private const int LatencyMs = 300;

    private readonly List<(Guid Id, string Name, string ProductiveProcess)> _lines =
    [
        (Id(1), "Bottling line", "Filling and capping"),
        (Id(2), "Packaging line", "Labeling and boxing")
    ];

    private readonly List<(Guid LineId, EquipmentSystemDto System)> _systems =
    [
        (Id(1), new(Id(101), "Filling machine", "Rotary liquid filler", "Operational")),
        (Id(1), new(Id(102), "Conveyor belt", "Main bottle conveyor", "Operational")),
        (Id(2), new(Id(103), "Labeling machine", "Adhesive label applicator", "Stopped"))
    ];

    // Tasks 201 and 202 are duplicates of each other, to exercise TAR-5 and TAR-6.
    private readonly List<TaskDto> _tasks =
    [
        new(Id(201), "Lubricate main bearings", MaintenanceType.Preventive, Criticality.Medium, Id(101)),
        new(Id(202), "lubricate main bearings ", MaintenanceType.Preventive, Criticality.Medium, Id(101)),
        new(Id(203), "Replace worn belt", MaintenanceType.Corrective, Criticality.High, Id(102)),
        new(Id(204), "Analyze motor vibration", MaintenanceType.Predictive, Criticality.Low, Id(102)),
        new(Id(205), "Clean label sensor", MaintenanceType.Preventive, Criticality.Low, Id(103))
    ];

    // Tasks hidden from the listings after being marked with TAR-6.
    private readonly HashSet<Guid> _markedAsDuplicate = [];

    // Tasks that belong to a valid plan and therefore cannot be reclassified.
    private readonly HashSet<Guid> _tasksInValidPlan = [Id(203)];

    /// <inheritdoc />
    public async Task<IReadOnlyList<LineSummaryDto>> GetLinesAsync(CancellationToken ct = default)
    {
        await DelayAsync(ct);

        return _lines
            .Select(l => new LineSummaryDto(
                l.Id, l.Name, l.ProductiveProcess, _systems.Count(s => s.LineId == l.Id)))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EquipmentSystemDto>> GetSystemsAsync(Guid lineId, CancellationToken ct = default)
    {
        await DelayAsync(ct);

        if (_lines.All(l => l.Id != lineId))
        {
            throw Error(HttpStatusCode.NotFound, "Line not found.");
        }

        return _systems.Where(s => s.LineId == lineId).Select(s => s.System).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TaskDto>> GetTasksAsync(TaskFilterDto filter, CancellationToken ct = default)
    {
        await DelayAsync(ct);

        return ActiveTasks()
            .Where(t => filter.LineId is null || LineOf(t.systemId) == filter.LineId)
            .Where(t => filter.SystemId is null || t.systemId == filter.SystemId)
            .Where(t => filter.Type is null || t.type == filter.Type)
            .Where(t => filter.Criticality is null || t.criticality == filter.Criticality)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<GetTaskResult> GetTaskAsync(Guid id, CancellationToken ct = default)
    {
        await DelayAsync(ct);

        var task = _tasks.Find(t => t.id == id);

        return task is null
            ? new GetTaskResult(GetTaskStatus.NotFound, null)
            : new GetTaskResult(GetTaskStatus.Found, task);
    }

    /// <inheritdoc />
    public async Task<CreateTaskResult> CreateTaskAsync(TaskCreateDto request, CancellationToken ct = default)
    {
        await DelayAsync(ct);

        if (LineOf(request.SystemId) is null)
        {
            throw Error(HttpStatusCode.BadRequest, "System not found.");
        }

        var description = TaskDuplicates.Normalize(request.Description);
        var existing = ActiveTasks().FirstOrDefault(t =>
            TaskDuplicates.Normalize(t.description) == description
            && t.systemId == request.SystemId
            && t.type == request.Type
            && t.criticality == request.Criticality);

        if (existing is not null)
        {
            return new CreateTaskResult(CreateTaskStatus.Duplicate, existing);
        }

        var created = new TaskDto(
            Guid.NewGuid(), request.Description, request.Type, request.Criticality, request.SystemId);
        _tasks.Add(created);

        return new CreateTaskResult(CreateTaskStatus.Created, created);
    }

    /// <inheritdoc />
    public async Task<ReclassifyTaskStatus> ReclassifyTaskAsync(Guid id, TaskUpdateDto request, CancellationToken ct = default)
    {
        await DelayAsync(ct);

        // Same precedence as the API: valid plan, then not found, then unauthorized.
        if (_tasksInValidPlan.Contains(id))
        {
            return ReclassifyTaskStatus.InValidPlan;
        }

        var index = _tasks.FindIndex(t => t.id == id);
        if (index < 0)
        {
            return ReclassifyTaskStatus.NotFound;
        }

        if (LineOf(request.SystemId) is null)
        {
            throw Error(HttpStatusCode.Unauthorized, "No access to the target system.");
        }

        _tasks[index] = _tasks[index] with
        {
            systemId = request.SystemId,
            type = request.Type,
            criticality = request.Criticality
        };

        return ReclassifyTaskStatus.Reclassified;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TaskDto>> GetDuplicateTasksAsync(CancellationToken ct = default)
    {
        await DelayAsync(ct);

        return TaskDuplicates.Group(ActiveTasks())
            .Where(group => group.Count > 1)
            .SelectMany(group => group)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<MarkDuplicateStatus> MarkAsDuplicateAsync(Guid id, CancellationToken ct = default)
    {
        await DelayAsync(ct);

        if (_tasks.All(t => t.id != id))
        {
            return MarkDuplicateStatus.NotFound;
        }

        _markedAsDuplicate.Add(id);
        return MarkDuplicateStatus.Marked;
    }

    private IEnumerable<TaskDto> ActiveTasks() => _tasks.Where(t => !_markedAsDuplicate.Contains(t.id));

    private Guid? LineOf(Guid systemId) =>
        _systems.Where(s => s.System.Id == systemId).Select(s => (Guid?)s.LineId).FirstOrDefault();

    private static Task DelayAsync(CancellationToken ct) => Task.Delay(LatencyMs, ct);

    private static HttpRequestException Error(HttpStatusCode status, string message) => new(message, null, status);

    private static Guid Id(int n) => new($"00000000-0000-0000-0000-{n:D12}");
}