namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Represents a maintenance task definition for an equipment system.
/// </summary>
public class MaintenanceTask : Entity
{
    /// <summary>
    /// Gets or sets the task description.
    /// </summary>
    public required string Description { get; set; }

    /// <summary>
    /// Gets or sets the equipment system identifier.
    /// </summary>
    public required Guid SystemId { get; set; }

    /// <summary>
    /// Gets or sets the task criticality level.
    /// </summary>
    public required Criticality Criticality { get; set; }

    /// <summary>
    /// Gets or sets the technician who created the task.
    /// </summary>
    public required Guid TechnicianCreatorId { get; set; }

    /// <summary>
    /// Gets or sets the task creation date.
    /// </summary>
    public required DateOnly CreationDate { get; set; }

    /// <summary>
    /// Gets or sets the task status.
    /// </summary>
    public required TaskStatus Status { get; set; }

    /// <summary>
    /// Gets or sets the maintenance type.
    /// </summary>
    public required MaintenanceType Type { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the parent equipment system.
    /// </summary>
    public EquipmentSystem EquipmentSystem { get; set; } = null!;

    /// <summary>
    /// Gets or sets the creating technician.
    /// </summary>
    public Technician Technician { get; set; } = null!;

    /// <summary>
    /// Gets or sets the plan tasks referencing this task.
    /// </summary>
    public ICollection<PlanTask> PlanTasks { get; set; } = new List<PlanTask>();

    /// <summary>
    /// Gets or sets the executions of this task.
    /// </summary>
    public ICollection<TaskExecution> TaskExecutions { get; set; } = new List<TaskExecution>();
}