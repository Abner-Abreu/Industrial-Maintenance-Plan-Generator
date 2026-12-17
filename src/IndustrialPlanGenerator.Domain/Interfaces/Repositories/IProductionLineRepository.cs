namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Entities;

/// <summary>
/// Repository for production line entities.
/// </summary>
public interface IProductionLineRepository
{
    /// <summary>
    /// Gets a production line by its identifier.
    /// </summary>
    Task<ProductionLine?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets a production line with its equipment systems.
    /// </summary>
    Task<ProductionLine?> GetWithEquipmentAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all production lines.
    /// </summary>
    Task<IReadOnlyList<ProductionLine>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Adds a new production line.
    /// </summary>
    Task AddAsync(ProductionLine line, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing production line.
    /// </summary>
    void Update(ProductionLine line);

    /// <summary>
    /// Removes a production line.
    /// </summary>
    void Remove(ProductionLine line);
}