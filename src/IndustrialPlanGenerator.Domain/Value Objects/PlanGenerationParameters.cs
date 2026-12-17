namespace IndustrialPlanGenerator.Domain.ValueObjects;

using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Exceptions;

/// <summary>
/// Parameters for generating a maintenance plan (RF-09).
/// </summary>
public sealed record PlanGenerationParameters
{
    /// <summary>
    /// Gets the proportion of preventive tasks (0-1).
    /// </summary>
    public double PreventiveProportion { get; }

    /// <summary>
    /// Gets the proportion of corrective tasks (0-1).
    /// </summary>
    public double CorrectiveProportion { get; }

    /// <summary>
    /// Gets the proportion of predictive tasks (0-1).
    /// </summary>
    public double PredictiveProportion { get; }

    /// <summary>
    /// Gets the target system coverage ratio (0-1).
    /// </summary>
    public double SystemCoverage { get; }

    /// <summary>
    /// Gets the total number of tasks in the plan (>0).
    /// </summary>
    public int TotalTasks { get; }

    /// <summary>
    /// Gets the minimum criticality level for included tasks.
    /// </summary>
    public Criticality MinCriticality { get; }

    /// <summary>
    /// Initializes a new instance with validation.
    /// </summary>
    /// <param name="preventiveProportion">Proportion of preventive tasks (0-1).</param>
    /// <param name="correctiveProportion">Proportion of corrective tasks (0-1).</param>
    /// <param name="predictiveProportion">Proportion of predictive tasks (0-1).</param>
    /// <param name="systemCoverage">Target system coverage ratio (0-1).</param>
    /// <param name="totalTasks">Total number of tasks in the plan (>0).</param>
    /// <param name="minCriticality">Minimum criticality level for included tasks.</param>
    /// <exception cref="DomainException">Thrown when validation fails.</exception>
    public PlanGenerationParameters(
        double preventiveProportion,
        double correctiveProportion,
        double predictiveProportion,
        double systemCoverage,
        int totalTasks,
        Criticality minCriticality)
    {
        if (preventiveProportion is < 0 or > 1 ||
            correctiveProportion is < 0 or > 1 ||
            predictiveProportion is < 0 or > 1)
            throw new DomainException("Each proportion must be in [0,1].");

        if (Math.Abs(preventiveProportion + correctiveProportion + predictiveProportion - 1.0) > 1e-6)
            throw new DomainException("All proportions must add 1.");

        if (systemCoverage is < 0 or > 1)
            throw new DomainException("System coverage must be in [0,1].");

        if (totalTasks <= 0)
            throw new DomainException("Total tasks must be a positive value.");

        PreventiveProportion = preventiveProportion;
        CorrectiveProportion = correctiveProportion;
        PredictiveProportion = predictiveProportion;
        SystemCoverage = systemCoverage;
        TotalTasks = totalTasks;
        MinCriticality = minCriticality;
    }
}