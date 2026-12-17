namespace IndustrialPlanGenerator.Domain.ValueObjects;

/// <summary>
/// Represents a generated maintenance plan (RF-09, RI-32).
/// </summary>
/// <param name="Tasks">Ordered list of selected tasks.</param>
/// <param name="Parameters">Generation parameters used.</param>
/// <param name="SystemCoverage">Achieved system coverage ratio.</param>
/// <param name="AllCriteriaMet">Whether all generation criteria were satisfied.</param>
public sealed record GeneratedPlan(
    IReadOnlyList<SelectedTask> Tasks,
    PlanGenerationParameters Parameters,
    double SystemCoverage,
    bool AllCriteriaMet);

    
