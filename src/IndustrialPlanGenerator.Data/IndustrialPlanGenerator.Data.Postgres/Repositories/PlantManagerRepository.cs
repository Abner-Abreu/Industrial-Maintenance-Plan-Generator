namespace IndustrialPlanGenerator.Data.Postgres.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// PostgreSQL implementation of <see cref="IPlantManagerRepository"/>.
/// </summary>
public class PlantManagerRepository : IPlantManagerRepository
{
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes a new instance.
    /// </summary>
    public PlantManagerRepository(AppDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<PlantManager?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return _context.PlantManagers
            .AsSplitQuery()
            .Include(pm => pm.PlanValidations)
            .FirstOrDefaultAsync(pm => pm.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(PlantManager manager, CancellationToken ct = default)
    {
        await _context.PlantManagers.AddAsync(manager, ct);
    }

    /// <inheritdoc />
    public void Remove(PlantManager manager)
    {
        manager.IsDeleted = true;
        _context.PlantManagers.Update(manager);
    }

    /// <inheritdoc />
    public void Update(PlantManager plantManager)
    {
        _context.PlantManagers.Update(plantManager);
    }
}
