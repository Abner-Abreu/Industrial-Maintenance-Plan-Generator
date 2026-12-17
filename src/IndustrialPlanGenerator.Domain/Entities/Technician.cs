namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;

/// <summary>
/// Represents a maintenance technician.
/// </summary>
public class Technician : Entity, ISoftDeletable
{
    /// <summary>
    /// Gets or sets the technician's specialty.
    /// </summary>
    public required string Specialty { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the production line assignments.
    /// </summary>
    public ICollection<TechnicianLine> Lines { get; set; } = new List<TechnicianLine>();

    /// <summary>
    /// Gets or sets the maintenance plans created by this technician.
    /// </summary>
    public ICollection<MaintenancePlan> MaintenancePlans { get; set; } = new List<MaintenancePlan>();

    /// <summary>
    /// Gets or sets the maintenance tasks created by this technician.
    /// </summary>
    public ICollection<MaintenanceTask> MaintenanceTasks { get; set; } = new List<MaintenanceTask>();

    /// <summary>
    /// Gets or sets the reinspection requests handled by this technician.
    /// </summary>
    public ICollection<ReinspectionRequest> ReinspectionRequests { get; set; } = new List<ReinspectionRequest>();
}