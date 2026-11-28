namespace IndustrialPlanGenerator.Domain.Services;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.ValueObjects;

/// <summary>
/// Domain service for generating maintenance task plans (RF-09).
/// </summary>
public interface ITaskPlanGenerator
{
    /// <summary>
    /// Generates a maintenance plan based on available tasks and systems.
    /// </summary>
    /// <param name="availableTasks">Maintenance tasks available for scheduling.</param>
    /// <param name="systemsOnline">Equipment systems currently online.</param>
    /// <param name="parameters">Generation parameters (proportions, coverage, etc.).</param>
    /// <param name="lineId">Production line identifier.</param>
    /// <param name="technicianCreatorId">Technician creating the plan.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The generated plan.</returns>
    GeneratedPlan Generate(
        IReadOnlyCollection<MaintenanceTask> availableTasks,
        IReadOnlyCollection<EquipmentSystem> systemsOnline,
        PlanGenerationParameters parameters,
        Guid lineId,
        Guid technicianCreatorId,
        CancellationToken ct = default);
}