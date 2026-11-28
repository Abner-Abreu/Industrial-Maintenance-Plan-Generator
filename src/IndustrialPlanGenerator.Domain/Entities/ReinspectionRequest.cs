namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Represents a request for reinspection of a task execution.
/// </summary>
public class ReinspectionRequest : Entity
{
    /// <summary>
    /// Gets or sets the task execution identifier.
    /// </summary>
    public required Guid ExecutionId { get; set; }

    /// <summary>
    /// Gets or sets the requesting operator identifier.
    /// </summary>
    public required Guid OperatorId { get; set; }

    /// <summary>
    /// Gets or sets the supporting technician identifier.
    /// </summary>
    public Guid? SupportTechnicianId { get; set; }

    /// <summary>
    /// Gets or sets the request date.
    /// </summary>
    public required DateOnly RequestDate { get; set; }

    /// <summary>
    /// Gets or sets the reinspection status.
    /// </summary>
    public required ReinspectionStatus Status { get; set; }

    /// <summary>
    /// Gets or sets the manual result description.
    /// </summary>
    public string? ManualResult { get; set; }

    /// <summary>
    /// Gets or sets the result date.
    /// </summary>
    public DateOnly? ResultDate { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the associated task execution.
    /// </summary>
    public TaskExecution TaskExecution { get; set; } = null!;

    /// <summary>
    /// Gets or sets the requesting operator.
    /// </summary>
    public Operator Operator { get; set; } = null!;

    /// <summary>
    /// Gets or sets the supporting technician.
    /// </summary>
    public Technician Technician { get; set; } = null!;
}