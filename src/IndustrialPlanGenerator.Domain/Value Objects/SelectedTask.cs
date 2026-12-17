namespace IndustrialPlanGenerator.Domain.ValueObjects;

/// <summary>
/// Represents a task selected for a maintenance plan with its execution order.
/// </summary>
/// <param name="TaskId">Identifier of the maintenance task.</param>
/// <param name="Order">Execution order within the plan.</param>
public sealed record SelectedTask(Guid TaskId, int Order);
