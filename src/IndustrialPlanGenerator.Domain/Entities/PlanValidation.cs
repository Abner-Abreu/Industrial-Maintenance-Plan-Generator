namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Represents a plant manager's validation of a maintenance plan.
/// </summary>
public class PlanValidation : Entity
{
    /// <summary>
    /// Gets or sets the maintenance plan identifier.
    /// </summary>
    public required Guid MaintenancePlanId { get; set; }

    /// <summary>
    /// Gets or sets the plant manager identifier.
    /// </summary>
    public required Guid PlantManagerId { get; set; }

    /// <summary>
    /// Gets or sets the validation date.
    /// </summary>
    public required DateOnly ValidationDate { get; set; }

    /// <summary>
    /// Gets or sets the validation observations.
    /// </summary>
    public required string Observations { get; set; }

    /// <summary>
    /// Gets or sets the validation result.
    /// </summary>
    public required ValidationResult Result { get; set; }

    /// <summary>
    /// Gets or sets whether a new plan is required.
    /// </summary>
    public required bool NewPlanRequired { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the validated maintenance plan.
    /// </summary>
    public MaintenancePlan MaintenancePlan { get; set; } = null!;

    /// <summary>
    /// Gets or sets the validating plant manager.
    /// </summary>
    public PlantManager PlantManager { get; set; } = null!;
}