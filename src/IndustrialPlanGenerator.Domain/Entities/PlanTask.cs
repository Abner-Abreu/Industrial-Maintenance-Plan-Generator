namespace IndustrialPlanGenerator.Domain.Entities;

/// <summary>
/// Junction entity linking a maintenance task to a plan with execution order.
/// </summary>
public class PlanTask
{
    /// <summary>
    /// Gets or sets the maintenance plan identifier.
    /// </summary>
    public required Guid PlanId { get; set; }

    /// <summary>
    /// Gets or sets the maintenance task identifier.
    /// </summary>
    public required Guid TaskId { get; set; }

    /// <summary>
    /// Gets or sets the execution order within the plan.
    /// </summary>
    public required int Order { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the parent maintenance plan.
    /// </summary>
    public MaintenancePlan MaintenancePlan { get; set; } = null!;

    /// <summary>
    /// Gets or sets the maintenance task.
    /// </summary>
    public MaintenanceTask MaintenanceTask { get; set; } = null!;
}