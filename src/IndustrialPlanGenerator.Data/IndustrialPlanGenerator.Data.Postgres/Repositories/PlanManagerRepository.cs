namespace IndustrialPlanGenerator.Data.Postgres.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

public class PlanManagerRepository : IPlanManagerRepository
{
    private readonly AppDbContext _context;

    public PlanManagerRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PlantManager?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.PlantManagers
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task AddAsync(PlantManager planManager, CancellationToken ct = default)
    {
        _context.PlantManagers.Add(planManager);
        await _context.SaveChangesAsync(ct);
    }

    public void Update(PlantManager planManager)
    {
        _context.PlantManagers.Update(planManager);
    }

    public void Remove(PlantManager planManager)
    {
        planManager.IsDeleted = true;
        _context.PlantManagers.Update(planManager);
    }
}
