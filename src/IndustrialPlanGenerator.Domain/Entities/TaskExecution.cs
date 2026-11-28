namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;

/// <summary>
/// Represents the execution of a maintenance task by an operator.
/// </summary>
public class TaskExecution : Entity
{
    /// <summary>
    /// Gets or sets the maintenance task identifier.
    /// </summary>
    public required Guid TaskId { get; set; }

    /// <summary>
    /// Gets or sets the plan assignment identifier.
    /// </summary>
    public required Guid AssignmentId { get; set; }

    /// <summary>
    /// Gets or sets the execution date.
    /// </summary>
    public required DateOnly Date { get; set; }

    /// <summary>
    /// Gets or sets the execution observations.
    /// </summary>
    public required string Observations { get; set; }

    /// <summary>
    /// Gets or sets whether the task was completed.
    /// </summary>
    public required bool Completed { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the parent plan assignment.
    /// </summary>
    public PlanAssignment PlanAssignment { get; set; } = null!;

    /// <summary>
    /// Gets or sets the executed maintenance task.
    /// </summary>
    public MaintenanceTask MaintenanceTask { get; set; } = null!;

    /// <summary>
    /// Gets or sets the reinspection requests for this execution.
    /// </summary>
    public ICollection<ReinspectionRequest> ReinspectionRequests { get; set; } = new List<ReinspectionRequest>();
}