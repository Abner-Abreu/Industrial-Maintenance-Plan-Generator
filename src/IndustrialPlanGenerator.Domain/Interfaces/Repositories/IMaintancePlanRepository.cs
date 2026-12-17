namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Entities;

/// <summary>
/// Repository for maintenance plan entities.
/// </summary>
public interface IMaintenancePlanRepository
{
    /// <summary>
    /// Gets a maintenance plan by its identifier.
    /// </summary>
    Task<MaintenancePlan?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets a maintenance plan with its parameters and tasks.
    /// </summary>
    Task<MaintenancePlan?> GetWithParametersAndTasksAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all maintenance plans for a production line.
    /// </summary>
    Task<IReadOnlyList<MaintenancePlan>> GetByLineAsync(Guid lineId, CancellationToken ct = default);

    /// <summary>
    /// Gets all maintenance plans created by a technician.
    /// </summary>
    Task<IReadOnlyList<MaintenancePlan>> GetByTechnicianCreatorAsync(Guid technicianId, CancellationToken ct = default);
    Task<IReadOnlyList<MaintenancePlan>> FindAsync(
    Guid? lineId, PlanStatus? status,
    Guid? techCreatorId, DateOnly? creationDate,
    CancellationToken ct = default);

    /// <summary>
    /// Adds a new maintenance plan.
    /// </summary>
    Task AddAsync(MaintenancePlan plan, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing maintenance plan.
    /// </summary>
    void Update(MaintenancePlan plan);

    /// <summary>
    /// Removes a maintenance plan.
    /// </summary>
    void Remove(MaintenancePlan plan);
}