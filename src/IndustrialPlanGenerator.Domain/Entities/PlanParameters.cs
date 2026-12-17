namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Stores the generation parameters used for a maintenance plan.
/// </summary>
public class PlanParameters : Entity
{
    /// <summary>
    /// Gets or sets the associated maintenance plan identifier.
    /// </summary>
    public required Guid PlanId { get; set; }

    /// <summary>
    /// Gets or sets the preventive task proportion.
    /// </summary>
    public required double PreventiveProportion { get; set; }

    /// <summary>
    /// Gets or sets the corrective task proportion.
    /// </summary>
    public required double CorrectiveProportion { get; set; }

    /// <summary>
    /// Gets or sets the predictive task proportion.
    /// </summary>
    public required double PredictiveProportion { get; set; }

    /// <summary>
    /// Gets or sets the total number of tasks.
    /// </summary>
    public required int TotalTasks { get; set; }

    /// <summary>
    /// Gets or sets the achieved system coverage.
    /// </summary>
    public required double SystemCoverage { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the parent maintenance plan.
    /// </summary>
    public MaintenancePlan MaintenancePlan { get; set; } = null!;
}