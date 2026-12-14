using IndustrialPlanGenerator.Domain.Enums;

namespace IndustrialPlanGenerator.Web.Client.Services.MyPlansService.Models;

/// <summary>
/// Execution state of a plan task, derived from its recorded executions.
/// </summary>
public enum TaskExecutionState
{
    /// <summary>No execution has been recorded yet.</summary>
    Pending,
    /// <summary>An execution was recorded as completed.</summary>
    Completed,
    /// <summary>Executions exist, but none was recorded as completed.</summary>
    NotCompleted
}

/// <summary>
/// Plan assigned to the signed-in operator, ready to be shown.
/// </summary>
/// <param name="AssignmentId">Identifier used to record task executions.</param>
/// <param name="PlanId">Identifier of the maintenance plan.</param>
/// <param name="LineName">Display name of the line the plan belongs to.</param>
/// <param name="AssignedOn">Date the plan was assigned.</param>
/// <param name="Tasks">Plan tasks ordered by their sequence.</param>
public sealed record MyPlanItem(
    Guid AssignmentId,
    Guid PlanId,
    string LineName,
    DateOnly AssignedOn,
    IReadOnlyList<MyPlanTaskItem> Tasks)
{
    /// <summary>Number of tasks already completed.</summary>
    public int CompletedTasks => Tasks.Count(task => task.State == TaskExecutionState.Completed);

    /// <summary>Total number of tasks in the plan.</summary>
    public int TotalTasks => Tasks.Count;
}

/// <summary>
/// Task of an assigned plan with its execution state.
/// </summary>
/// <param name="Id">Task identifier.</param>
/// <param name="Description">Task description.</param>
/// <param name="Type">Maintenance type.</param>
/// <param name="Criticality">Task criticality.</param>
/// <param name="Order">Position of the task inside the plan.</param>
/// <param name="State">Execution state derived from the recorded executions.</param>
/// <param name="Executions">Executions recorded for the task, newest first.</param>
public sealed record MyPlanTaskItem(
    Guid Id,
    string Description,
    MaintenanceType Type,
    Criticality Criticality,
    int Order,
    TaskExecutionState State,
    IReadOnlyList<TaskExecutionItem> Executions);

/// <summary>
/// Execution recorded for a plan task.
/// </summary>
/// <param name="Id">Execution identifier.</param>
/// <param name="Date">Execution date. Null until the API returns it.</param>
/// <param name="Completed">Whether the task was reported as completed.</param>
/// <param name="Observations">Observations written by the operator.</param>
public sealed record TaskExecutionItem(Guid Id, DateOnly? Date, bool Completed, string? Observations);
