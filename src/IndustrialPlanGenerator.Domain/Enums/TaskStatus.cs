namespace IndustrialPlanGenerator.Domain.Entities;

/// <summary>
/// Status of a maintenance task in a plan.
/// </summary>
public enum TaskStatus
{
    /// <summary>Task is active in the plan.</summary>
    Active,
    /// <summary>Task is a duplicate of another task.</summary>
    Duplicated
}