namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;

public interface IPlanManagerRepository
{
    Task<PlantManager?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(PlantManager plantManager, CancellationToken ct = default);
    void Update(PlantManager plantManager);
    void Remove(PlantManager plantManager);
}