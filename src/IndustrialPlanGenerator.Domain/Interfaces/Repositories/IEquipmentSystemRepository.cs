namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Entities;

/// <summary>
/// Repository for equipment system entities.
/// </summary>
public interface IEquipmentSystemRepository
{
    /// <summary>
    /// Gets an equipment system by its identifier.
    /// </summary>
    Task<EquipmentSystem?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all equipment systems for a production line.
    /// </summary>
    Task<IReadOnlyList<EquipmentSystem>> GetByLineaAsync(Guid lineId, CancellationToken ct = default);

    /// <summary>
    /// Adds a new equipment system.
    /// </summary>
    Task AddAsync(EquipmentSystem equipment, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing equipment system.
    /// </summary>
    void Update(EquipmentSystem equipment);

    /// <summary>
    /// Removes an equipment system.
    /// </summary>
    void Remove(EquipmentSystem equipment);
}