namespace IndustrialPlanGenerator.Data.Postgres.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Data.Postgres;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// PostgreSQL implementation of <see cref="IMaintenancePlanRepository"/>.
/// </summary>
public class MaintenancePlanRepository : IMaintenancePlanRepository
{
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes a new instance.
    /// </summary>
    public MaintenancePlanRepository(AppDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<MaintenancePlan?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Plans
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<MaintenancePlan?> GetWithParametersAndTasksAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Plans
            .Include(t => t.PlanParameters)
            .Include(t => t.PlanTasks)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<MaintenancePlan>> GetByLineAsync(Guid lineId, CancellationToken ct = default)
    {
        return await _context.Plans
            .Where(t => t.LineId == lineId)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<MaintenancePlan>> GetByTechnicianCreatorAsync(Guid technicianId, CancellationToken ct = default)
    {
        return await _context.Plans
            .Where(t => t.TechnicianCreatorId == technicianId)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(MaintenancePlan plan, CancellationToken ct = default)
    {
        await _context.Plans.AddAsync(plan, ct);
    }

    /// <inheritdoc />
    public void Update(MaintenancePlan plan)
    {
        _context.Plans.Update(plan);
    }

    /// <inheritdoc />
    public void Remove(MaintenancePlan plan)
    {
        _context.Plans.Remove(plan);
    }
}