namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Repository for maintenance task entities.
/// </summary>
public interface IMaintenanceTaskRepository
{
    /// <summary>
    /// Gets a maintenance task by its identifier.
    /// </summary>
    Task<MaintenanceTask?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Checks if an active task with the same properties already exists (RI-29).
    /// </summary>
    Task<bool> IsActiveTaskDuplicatedAsync(
        string description, Guid equipmentId,
        MaintenanceType type, Criticality criticality,
        CancellationToken ct = default);

    /// <summary>
    /// Finds active tasks matching the criteria (RF-08).
    /// </summary>
    Task<IReadOnlyList<MaintenanceTask>> FindAsync(
        Guid? equipmentId, Guid? lineId,
        MaintenanceType? type, Criticality? criticality,
        CancellationToken ct = default);

    /// <summary>
    /// Gets multiple tasks by their identifiers.
    /// </summary>
    Task<IReadOnlyList<MaintenanceTask>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default);

    /// <summary>
    /// Adds a new maintenance task.
    /// </summary>
    Task AddAsync(MaintenanceTask task, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing maintenance task.
    /// </summary>
    void Update(MaintenanceTask task);

    /// <summary>
    /// Removes a maintenance task.
    /// </summary>
    void Remove(MaintenanceTask task);
}