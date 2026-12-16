using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Web.Client.Components.Table;
using IndustrialPlanGenerator.Web.Client.Models;
using IndustrialPlanGenerator.Web.Client.Services.MyPlansService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.MyPlansService;

/// <summary>
/// In-memory implementation of <see cref="IMyPlansService"/> for UI development
/// without a seeded database. It returns demo plans and keeps the executions
/// recorded during the browser session. The PDF export is delegated to the
/// server-side exporter, since QuestPDF cannot run in WebAssembly.
/// </summary>
public sealed class MockMyPlansService(HttpClient http) : IMyPlansService
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    // Fixed plan ids keep the demo data stable between reloads.
    private static readonly Guid AssignmentA = Guid.Parse("a0000001-0000-0000-0000-000000000001");
    private static readonly Guid AssignmentB = Guid.Parse("a0000002-0000-0000-0000-000000000002");
    private static readonly Guid AssignmentC = Guid.Parse("a0000003-0000-0000-0000-000000000003");

    private static readonly Guid PlanA = Guid.Parse("b0000001-0000-0000-0000-000000000001");
    private static readonly Guid PlanB = Guid.Parse("b0000002-0000-0000-0000-000000000002");
    private static readonly Guid PlanC = Guid.Parse("b0000003-0000-0000-0000-000000000003");

    // Demo assignments: a plan with mixed states, one with pending work left
    // and one fully completed.
    private readonly List<MyPlanItem> _plans = CreateDemoPlans();

    /// <inheritdoc />
    public Task<ServiceResult<IReadOnlyList<MyPlanItem>>> LoadMyPlansAsync(
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        IReadOnlyList<MyPlanItem> plans = _plans
            .OrderByDescending(plan => plan.AssignedOn)
            .ToList();

        return Task.FromResult(ServiceResult<IReadOnlyList<MyPlanItem>>.Success(plans));
    }

    /// <inheritdoc />
    public Task<ServiceResult<TaskExecutionItem>> RecordExecutionAsync(
        Guid assignmentId,
        Guid taskId,
        bool completed,
        string observations,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var planIndex = _plans.FindIndex(plan => plan.AssignmentId == assignmentId);
        if (planIndex < 0)
        {
            return Task.FromResult(ServiceResult<TaskExecutionItem>.Failure(
                "The assignment was not found."));
        }

        var plan = _plans[planIndex];
        var task = plan.Tasks.FirstOrDefault(item => item.Id == taskId);
        if (task is null)
        {
            return Task.FromResult(ServiceResult<TaskExecutionItem>.Failure(
                "The task does not belong to this assignment."));
        }

        if (task.State == TaskExecutionState.Completed)
        {
            return Task.FromResult(ServiceResult<TaskExecutionItem>.Failure(
                "This task is already recorded as completed."));
        }

        // The server sets the execution date, so the demo uses the current day.
        var record = new TaskExecutionItem(
            Guid.CreateVersion7(),
            DateOnly.FromDateTime(DateTime.UtcNow),
            completed,
            observations);

        var updatedTask = task with
        {
            State = completed ? TaskExecutionState.Completed : TaskExecutionState.NotCompleted,
            Executions = task.Executions.Prepend(record).ToList()
        };

        _plans[planIndex] = plan with
        {
            Tasks = plan.Tasks
                .Select(item => item.Id == taskId ? updatedTask : item)
                .ToList()
        };

        return Task.FromResult(ServiceResult<TaskExecutionItem>.Success(record));
    }

    /// <inheritdoc />
    public Task<ServiceResult<byte[]>> ExportTasksPdfAsync(
        TableSnapshot snapshot,
        string title,
        CancellationToken ct = default)
        => TablePdfRequest.ExportAsync(http, snapshot, title, ct);

    /// <summary>
    /// Builds the demo assignments with tasks in different execution states.
    /// </summary>
    private static List<MyPlanItem> CreateDemoPlans()
    {
        var planA = new MyPlanItem(
            AssignmentA,
            PlanA,
            "Line A - Assembly",
            Today.AddDays(-2),
            [
                new MyPlanTaskItem(
                    Guid.CreateVersion7(),
                    "Check oil level and refill if needed",
                    MaintenanceType.Preventive,
                    Criticality.High,
                    1,
                    TaskExecutionState.Completed,
                    [new TaskExecutionItem(Guid.CreateVersion7(), RecentDate(), true, "Oil topped up to the mark.")]),
                new MyPlanTaskItem(
                    Guid.CreateVersion7(),
                    "Inspect drive belts for wear",
                    MaintenanceType.Preventive,
                    Criticality.Medium,
                    2,
                    TaskExecutionState.Pending,
                    []),
                new MyPlanTaskItem(
                    Guid.CreateVersion7(),
                    "Replace hydraulic filter",
                    MaintenanceType.Preventive,
                    Criticality.High,
                    3,
                    TaskExecutionState.Pending,
                    []),
                new MyPlanTaskItem(
                    Guid.CreateVersion7(),
                    "Clean the work area",
                    MaintenanceType.Preventive,
                    Criticality.Low,
                    4,
                    TaskExecutionState.NotCompleted,
                    [new TaskExecutionItem(Guid.CreateVersion7(), RecentDate(), false, "Area blocked by pallets; access not possible.")])
            ]);

        var planB = new MyPlanItem(
            AssignmentB,
            PlanB,
            "Line A - Assembly",
            Today.AddDays(-5),
            [
                new MyPlanTaskItem(
                    Guid.CreateVersion7(),
                    "Replace damaged conveyor rollers",
                    MaintenanceType.Corrective,
                    Criticality.High,
                    1,
                    TaskExecutionState.Completed,
                    [new TaskExecutionItem(Guid.CreateVersion7(), RecentDate(), true, "Rollers replaced and tested.")]),
                new MyPlanTaskItem(
                    Guid.CreateVersion7(),
                    "Verify emergency stop response",
                    MaintenanceType.Preventive,
                    Criticality.High,
                    2,
                    TaskExecutionState.Pending,
                    []),
                new MyPlanTaskItem(
                    Guid.CreateVersion7(),
                    "Check sensor calibration",
                    MaintenanceType.Predictive,
                    Criticality.Medium,
                    3,
                    TaskExecutionState.Pending,
                    [])
            ]);

        var planC = new MyPlanItem(
            AssignmentC,
            PlanC,
            "Line B - Packaging",
            Today.AddDays(-8),
            [
                new MyPlanTaskItem(
                    Guid.CreateVersion7(),
                    "Torque check on motor mounts",
                    MaintenanceType.Preventive,
                    Criticality.Medium,
                    1,
                    TaskExecutionState.Completed,
                    [new TaskExecutionItem(Guid.CreateVersion7(), RecentDate(), true, "All mounts within torque range.")]),
                new MyPlanTaskItem(
                    Guid.CreateVersion7(),
                    "Inspect safety guards",
                    MaintenanceType.Preventive,
                    Criticality.High,
                    2,
                    TaskExecutionState.Completed,
                    [new TaskExecutionItem(Guid.CreateVersion7(), RecentDate(), true, "Guards in place and undamaged.")])
            ]);

        return [planA, planB, planC];
    }

    /// <summary>
    /// Returns a random date within the last five days for demo executions.
    /// </summary>
    private static DateOnly RecentDate() => Today.AddDays(-Random.Shared.Next(1, 6));
}
