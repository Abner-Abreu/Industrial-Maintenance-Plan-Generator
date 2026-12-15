using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;

namespace IndustrialPlanGenerator.Web.Client.Services.PlanGeneratorService.Models;

/// <summary>
/// Maintenance task offered to the plan generator, with its system name already resolved
/// because the task endpoints only return the system identifier.
/// </summary>
/// <param name="Id">Task identifier.</param>
/// <param name="Description">Task description.</param>
/// <param name="Type">Maintenance type.</param>
/// <param name="Criticality">Task criticality.</param>
/// <param name="SystemId">Identifier of the system the task belongs to.</param>
/// <param name="SystemName">Display name of the system, or a fallback when it cannot be resolved.</param>
public sealed record GeneratorTask(
    Guid Id,
    string Description,
    MaintenanceType Type,
    Criticality Criticality,
    Guid SystemId,
    string SystemName);

/// <summary>
/// Everything the task pool of a selected line needs: its tasks and its systems.
/// </summary>
/// <param name="Tasks">Tasks available in the line, with their system names resolved.</param>
/// <param name="Systems">Systems of the line, including those without tasks.</param>
public sealed record LineContext(
    IReadOnlyList<GeneratorTask> Tasks,
    IReadOnlyList<EquipmentSystemDto> Systems);

/// <summary>
/// Generation parameters as entered by the technician, expressed as whole percentages
/// to keep the UI free of rounding artefacts. The service converts them to the 0-1
/// fractions expected by the API.
/// </summary>
/// <param name="PreventivePercent">Requested preventive proportion, 0-100.</param>
/// <param name="CorrectivePercent">Requested corrective proportion, 0-100.</param>
/// <param name="PredictivePercent">Requested predictive proportion, 0-100.</param>
/// <param name="TotalTasks">Requested number of tasks in the plan.</param>
/// <param name="SystemCoveragePercent">Requested system coverage, 0-100.</param>
/// <param name="MinCriticality">Lowest criticality a selected task may have to meet the criterion.</param>
public sealed record GenerationParameters(
    int PreventivePercent,
    int CorrectivePercent,
    int PredictivePercent,
    int TotalTasks,
    int SystemCoveragePercent,
    Criticality MinCriticality)
{
    /// <summary>Sum of the three maintenance-type proportions.</summary>
    public int TotalProportionPercent => PreventivePercent + CorrectivePercent + PredictivePercent;

    /// <summary>
    /// True when the parameters satisfy the API rules: proportions add up to 100,
    /// there is at least one task and every percentage is in range.
    /// </summary>
    public bool IsValid =>
        PreventivePercent >= 0 &&
        CorrectivePercent >= 0 &&
        PredictivePercent >= 0 &&
        TotalProportionPercent == 100 &&
        TotalTasks > 0 &&
        SystemCoveragePercent is >= 0 and <= 100;
}

/// <summary>
/// Task selection strategy understood by the generation API.
/// The numeric values match the backend <c>Strategy</c> enum.
/// </summary>
public enum GenerationStrategy
{
    /// <summary>Balance the requested maintenance-type mix and system coverage.</summary>
    TypeAndCoverage = 0,

    /// <summary>Prioritise the most critical tasks; proportions and coverage are not applied.</summary>
    CriticalityPriority = 1
}

/// <summary>
/// Request sent to the preview (PLN-1) and create (PLN-2) endpoints.
/// </summary>
/// <param name="LineId">Line the plan belongs to.</param>
/// <param name="Parameters">Parameters entered by the technician.</param>
/// <param name="SelectedTasks">
/// Tasks checked by the technician. When empty, the algorithm chooses from every task
/// in the line; otherwise the checked tasks restrict the candidate pool.
/// </param>
/// <param name="Strategy">Task selection strategy.</param>
public sealed record PlanGenerationRequest(
    Guid LineId,
    GenerationParameters Parameters,
    IReadOnlyList<GeneratorTask> SelectedTasks,
    GenerationStrategy Strategy);

/// <summary>
/// Task selected by the generation algorithm, in execution order.
/// </summary>
/// <param name="Order">One-based execution order.</param>
/// <param name="TaskId">Task identifier.</param>
/// <param name="Description">Task description.</param>
/// <param name="Type">Maintenance type.</param>
/// <param name="Criticality">Task criticality.</param>
/// <param name="SystemId">Identifier of the system the task belongs to.</param>
/// <param name="SystemName">Display name of the system, or a fallback when it cannot be resolved.</param>
public sealed record PreviewTask(
    int Order,
    Guid TaskId,
    string Description,
    MaintenanceType Type,
    Criticality Criticality,
    Guid SystemId,
    string SystemName);

/// <summary>
/// Criteria verdict returned by the preview endpoint (PLN-1).
/// </summary>
/// <param name="InsufficientTasks">True when fewer tasks than requested were selected.</param>
/// <param name="MinCriticalityMet">True when no selected task is below the requested minimum criticality.</param>
/// <param name="MinSystemCoverageMet">True when the achieved coverage meets the requested one.</param>
/// <param name="TotalTasks">Number of tasks actually selected.</param>
/// <param name="SystemCoveragePercent">Achieved system coverage, 0-100.</param>
/// <param name="TypeCounts">Number of selected tasks per maintenance type.</param>
public sealed record PreviewCriteria(
    bool InsufficientTasks,
    bool MinCriticalityMet,
    bool MinSystemCoverageMet,
    int TotalTasks,
    double SystemCoveragePercent,
    IReadOnlyDictionary<MaintenanceType, int> TypeCounts)
{
    /// <summary>
    /// True when the three hard criteria are satisfied. Matches the value stored by PLN-2
    /// in <c>MaintenancePlan.AllCriteriaMet</c>.
    /// </summary>
    public bool AllCriteriaMet => !InsufficientTasks && MinCriticalityMet && MinSystemCoverageMet;
}

/// <summary>
/// Result of a successful preview: the selected tasks and the criteria verdict.
/// </summary>
/// <param name="Tasks">Selected tasks in execution order.</param>
/// <param name="Criteria">Criteria verdict.</param>
public sealed record PlanPreview(
    IReadOnlyList<PreviewTask> Tasks,
    PreviewCriteria Criteria);
