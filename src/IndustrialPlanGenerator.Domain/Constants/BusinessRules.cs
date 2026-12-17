namespace IndustrialPlanGenerator.Domain.Constants;

/// <summary>
/// Business rule constants used across the domain.
/// </summary>
public static class BusinessRules
{
    /// <summary>
    /// Minimum age for operators (RI-27).
    /// </summary>
    public const int MinimumOperatorAge = 18;

    /// <summary>
    /// Maximum number of unfulfilled tasks shown in dashboard (RF-22).
    /// </summary>
    public const int TopUnfulfilledTasksCount = 10;

    /// <summary>
    /// Maximum tasks allowed in a single maintenance plan.
    /// </summary>
    public const int MaxTasksPerPlan = 100;

    /// <summary>
    /// Equipment status cache time-to-live (RNF-03 / RNF-01).
    /// </summary>
    public static readonly TimeSpan EquipmentStatusCacheTtl = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Maximum length for task description validation.
    /// </summary>
    public const int MaxTaskDescriptionLength = 500;

    /// <summary>
    /// Maximum length for observation text validation.
    /// </summary>
    public const int MaxObservationLength = 1000;
}