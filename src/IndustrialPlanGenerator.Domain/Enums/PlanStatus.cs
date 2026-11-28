namespace IndustrialPlanGenerator.Domain.Entities;

/// <summary>
/// Status of a maintenance plan in its lifecycle.
/// </summary>
public enum PlanStatus
{
    /// <summary>Plan has been generated but not yet validated.</summary>
    Generated,
    /// <summary>Plan has been validated by plant manager.</summary>
    Validated,
    /// <summary>Plan has been rejected during validation.</summary>
    Rejected
}