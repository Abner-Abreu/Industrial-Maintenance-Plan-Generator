namespace IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Status of a reinspection request.
/// </summary>
public enum ReinspectionStatus
{
    /// <summary>Reinspection requested, awaiting processing.</summary>
    Pending,
    /// <summary>Reinspection is currently being performed.</summary>
    InProgress,
    /// <summary>Reinspection has been completed.</summary>
    Completed
}