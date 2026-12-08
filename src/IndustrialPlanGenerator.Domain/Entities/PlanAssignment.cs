namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;

/// <summary>
/// Represents the assignment of a maintenance plan to an operator.
/// </summary>
public class PlanAssignment : Entity, ISoftDeletable
{
    /// <summary>
    /// Gets or sets the maintenance plan identifier.
    /// </summary>
    public required Guid PlanId { get; set; }

    /// <summary>
    /// Gets or sets the operator identifier.
    /// </summary>
    public required Guid OperatorId { get; set; }

    /// <summary>
    /// Gets or sets the assignment date.
    /// </summary>
    public required DateOnly AssignmentDate { get; set; }

    /// <inheritdoc />
    public required bool IsDeleted { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the maintenance plan.
    /// </summary>
    public MaintenancePlan MaintenancePlan { get; set; } = null!;

    /// <summary>
    /// Gets or sets the assigned operator.
    /// </summary>
    public Operator Operator { get; set; } = null!;

    /// <summary>
    /// Gets or sets the task executions for this assignment.
    /// </summary>
    public ICollection<TaskExecution> TaskExecutions { get; set; } = new List<TaskExecution>();
}