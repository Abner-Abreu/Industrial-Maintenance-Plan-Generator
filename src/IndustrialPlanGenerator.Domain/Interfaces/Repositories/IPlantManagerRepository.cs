namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Entities;

public interface IPlantManagerRepository
{
    /// <summary>
    /// Gets a plant manager by identifier.
    /// </summary>
    Task<PlantManager?> GetByIdAsync(Guid id, CancellationToken ct = default);
    
    /// <summary>
    /// Adds a plant manager.
    /// </summary>
    Task AddAsync(PlantManager plantManager, CancellationToken ct = default);

    /// <summary>
    /// Updates a plant manager.
    /// </summary>
    void Update(PlantManager plantManager);

    /// <summary>
    /// Removes a plant manager.
    /// </summary>
    void Remove(PlantManager plantManager);

}