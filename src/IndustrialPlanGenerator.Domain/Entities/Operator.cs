namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;

/// <summary>
/// Represents a production line operator.
/// </summary>
public class Operator : Entity, ISoftDeletable
{
    /// <summary>
    /// Gets or sets the operator age (minimum 18 per RI-27).
    /// </summary>
    public required int Age { get; set; }

    /// <summary>
    /// Gets or sets the assigned shift identifier.
    /// </summary>
    public required Guid ShiftId { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the assigned shift.
    /// </summary>
    public Shift Shift { get; set; } = null!;

    /// <summary>
    /// Gets or sets the production line assignments.
    /// </summary>
    public ICollection<OperatorLine> Lines { get; set; } = new List<OperatorLine>();

    /// <summary>
    /// Gets or sets the plan assignments.
    /// </summary>
    public ICollection<PlanAssignment> Plans { get; set; } = new List<PlanAssignment>();

    /// <summary>
    /// Gets or sets the reinspection requests.
    /// </summary>
    public ICollection<ReinspectionRequest> ReinspectionRequests { get; set; } = new List<ReinspectionRequest>();
}