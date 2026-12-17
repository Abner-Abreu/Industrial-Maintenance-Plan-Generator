namespace IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Result of a plan validation by plant manager.
/// </summary>
public enum ValidationResult
{
    /// <summary>Plan was approved.</summary>
    Approved,
    /// <summary>Plan was rejected.</summary>
    Rejected
}