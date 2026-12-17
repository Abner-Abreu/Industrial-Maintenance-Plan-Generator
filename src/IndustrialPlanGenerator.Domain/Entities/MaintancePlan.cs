namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Represents a maintenance plan for a production line.
/// </summary>
public class MaintenancePlan : Entity
{
    /// <summary>
    /// Gets or sets the production line identifier.
    /// </summary>
    public required Guid LineId { get; set; }

    /// <summary>
    /// Gets or sets the technician who created the plan.
    /// </summary>
    public required Guid TechnicianCreatorId { get; set; }

    /// <summary>
    /// Gets or sets the plan creation date.
    /// </summary>
    public required DateOnly CreationDate { get; set; }

    /// <summary>
    /// Gets or sets the current plan status.
    /// </summary>
    public required PlanStatus Status { get; set; }

    /// <summary>
    /// Gets or sets whether all generation criteria were met (RI-32).
    /// </summary>
    public required bool AllCriteriaMet { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the production line.
    /// </summary>
    public ProductionLine Line { get; set; } = null!;

    /// <summary>
    /// Gets or sets the creating technician.
    /// </summary>
    public Technician Technician { get; set; } = null!;

    /// <summary>
    /// Gets or sets the plan generation parameters.
    /// </summary>
    public PlanParameters? PlanParameters { get; set; }

    /// <summary>
    /// Gets or sets the tasks in this plan.
    /// </summary>
    public ICollection<PlanTask> PlanTasks { get; set; } = new List<PlanTask>();

    /// <summary>
    /// Gets or sets the plan validations.
    /// </summary>
    public ICollection<PlanValidation> PlanValidations { get; set; } = new List<PlanValidation>();

    /// <summary>
    /// Gets or sets the plan assignments to operators.
    /// </summary>
    public ICollection<PlanAssignment> PlanAssignments { get; set; } = new List<PlanAssignment>();
}