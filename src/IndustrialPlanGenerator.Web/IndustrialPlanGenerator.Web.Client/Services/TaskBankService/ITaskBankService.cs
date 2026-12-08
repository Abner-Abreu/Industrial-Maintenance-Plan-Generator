using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.TaskBank;

namespace IndustrialPlanGenerator.Web.Client.Services.TaskBankService;

/// <summary>
/// Client service for the task bank page (RF-06, RF-07, RF-08).
/// </summary>
/// <remarks>
/// Unexpected failures throw <see cref="HttpRequestException"/> with its StatusCode set.
/// StatusCode is null when no HTTP response was received (for example, a network failure).
/// The task endpoints (TAR-*) answer 401 both for an invalid session and for a user without
/// access to the line or task, so a 401 does not always mean that the session expired.
/// </remarks>
public interface ITaskBankService
{
    /// <summary>Lists the production lines visible to the user.</summary>
    /// <remarks>Endpoint: LIN-1. Role: any authenticated user.</remarks>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The visible lines, or an empty list.</returns>
    /// <exception cref="HttpRequestException">401 Unauthorized.</exception>
    Task<IReadOnlyList<LineSummaryDto>> GetLinesAsync(CancellationToken ct = default);

    /// <summary>Lists the systems or equipment of a line.</summary>
    /// <remarks>Endpoint: SIS-1. Role: any authenticated user with access to the line.</remarks>
    /// <param name="lineId">Line ID.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The systems of the line, or an empty list.</returns>
    /// <exception cref="HttpRequestException">401 Unauthorized, 403 Forbidden, 404 Not Found.</exception>
    Task<IReadOnlyList<EquipmentSystemDto>> GetSystemsAsync(Guid lineId, CancellationToken ct = default);

    /// <summary>Lists the tasks of the bank that match the filter. Null filter fields are ignored.</summary>
    /// <remarks>Endpoint: TAR-1. Roles: Technician, PlantManager, Administrator.</remarks>
    /// <param name="filter">Line, system, maintenance type and criticality, all optional.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The matching tasks, or an empty list.</returns>
    /// <exception cref="HttpRequestException">401 Unauthorized, 403 Forbidden.</exception>
    Task<IReadOnlyList<TaskDto>> GetTasksAsync(TaskFilterDto filter, CancellationToken ct = default);

    /// <summary>Gets a single task.</summary>
    /// <remarks>Endpoint: TAR-2. Roles: Technician, PlantManager, Administrator.</remarks>
    /// <param name="id">Task ID.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The task, or a <see cref="GetTaskStatus.NotFound"/> result.</returns>
    /// <exception cref="HttpRequestException">401 Unauthorized, 403 Forbidden.</exception>
    Task<GetTaskResult> GetTaskAsync(Guid id, CancellationToken ct = default);

    /// <summary>Adds a task to the bank, unless an equal one already exists.</summary>
    /// <remarks>Endpoint: TAR-3. Role: Technician.</remarks>
    /// <param name="request">Description, system, maintenance type and criticality.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created task, or the existing one when it is a duplicate (409).</returns>
    /// <exception cref="HttpRequestException">400 Bad Request, 401 Unauthorized, 403 Forbidden.</exception>
    Task<CreateTaskResult> CreateTaskAsync(TaskCreateDto request, CancellationToken ct = default);

    /// <summary>Changes the system, maintenance type and criticality of a task.</summary>
    /// <remarks>Endpoint: TAR-4. Role: Technician. The description cannot be changed.</remarks>
    /// <param name="id">Task ID.</param>
    /// <param name="request">New classification.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The outcome, including not found (404) and task in a valid plan (422).</returns>
    /// <exception cref="HttpRequestException">401 Unauthorized, 403 Forbidden.</exception>
    Task<ReclassifyTaskStatus> ReclassifyTaskAsync(Guid id, TaskUpdateDto request, CancellationToken ct = default);

    /// <summary>Lists the duplicated tasks as a flat list.</summary>
    /// <remarks>
    /// Endpoint: TAR-5. Role: Administrator.
    /// Use <see cref="TaskDuplicates.Group"/> to group the result.
    /// </remarks>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The duplicated tasks, or an empty list.</returns>
    /// <exception cref="HttpRequestException">401 Unauthorized, 403 Forbidden.</exception>
    Task<IReadOnlyList<TaskDto>> GetDuplicateTasksAsync(CancellationToken ct = default);

    /// <summary>Marks a task as duplicated.</summary>
    /// <remarks>Endpoint: TAR-6. Role: Administrator.</remarks>
    /// <param name="id">Task ID.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The outcome, including not found (404).</returns>
    /// <exception cref="HttpRequestException">401 Unauthorized, 403 Forbidden.</exception>
    Task<MarkDuplicateStatus> MarkAsDuplicateAsync(Guid id, CancellationToken ct = default);
}

/// <summary>Outcome of getting a task.</summary>
public enum GetTaskStatus
{
    /// <summary>The task was found.</summary>
    Found,

    /// <summary>There is no task with that ID.</summary>
    NotFound
}

/// <summary>Result of getting a task.</summary>
/// <param name="Status">Outcome.</param>
/// <param name="Task">The task; null when not found.</param>
public sealed record GetTaskResult(GetTaskStatus Status, TaskDto? Task);

/// <summary>Outcome of creating a task.</summary>
public enum CreateTaskStatus
{
    /// <summary>The task was created.</summary>
    Created,

    /// <summary>An equal task already exists.</summary>
    Duplicate
}

/// <summary>Result of creating a task.</summary>
/// <param name="Status">Outcome.</param>
/// <param name="Task">The new task, or the existing one when duplicated.</param>
public sealed record CreateTaskResult(CreateTaskStatus Status, TaskDto Task);

/// <summary>Outcome of reclassifying a task.</summary>
public enum ReclassifyTaskStatus
{
    /// <summary>The task was reclassified.</summary>
    Reclassified,

    /// <summary>There is no task with that ID.</summary>
    NotFound,

    /// <summary>The task belongs to a valid plan and cannot be changed.</summary>
    InValidPlan
}

/// <summary>Outcome of marking a task as duplicated.</summary>
public enum MarkDuplicateStatus
{
    /// <summary>The task was marked.</summary>
    Marked,

    /// <summary>There is no task with that ID.</summary>
    NotFound
}

/// <summary>Client-side helpers for duplicated tasks (RF-07).</summary>
public static class TaskDuplicates
{
    /// <summary>
    /// Normalizes a description for comparison: ignores case and leading or trailing spaces.
    /// </summary>
    /// <param name="description">Task description.</param>
    /// <returns>The normalized description.</returns>
    public static string Normalize(string description) => description.Trim().ToUpperInvariant();

    /// <summary>Groups tasks that share description, system, maintenance type and criticality.</summary>
    /// <param name="tasks">Tasks to group.</param>
    /// <returns>One list per group, in order of first appearance.</returns>
    public static IReadOnlyList<IReadOnlyList<TaskDto>> Group(IEnumerable<TaskDto> tasks) =>
        tasks
            .GroupBy(t => (Description: Normalize(t.description), t.systemId, t.type, t.criticality))
            .Select(g => (IReadOnlyList<TaskDto>)g.ToList())
            .ToList();
}