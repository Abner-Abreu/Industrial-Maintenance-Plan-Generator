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
            .AsSplitQuery()
            .Include(p => p.Technician)
            .Include(p => p.PlanParameters)
            .Include(p => p.PlanTasks).ThenInclude(pt => pt.MaintenanceTask).ThenInclude(t => t.EquipmentSystem)
            .Include(p => p.PlanValidations)
            .Include(p => p.PlanAssignments).ThenInclude(a => a.TaskExecutions).ThenInclude(e => e.MaintenanceTask)
            .Include(p => p.PlanAssignments).ThenInclude(a => a.TaskExecutions).ThenInclude(e => e.ReinspectionRequests)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<MaintenancePlan?> GetWithParametersAndTasksAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Plans
            .AsSplitQuery()
            .Include(p => p.PlanParameters)
            .Include(p => p.PlanTasks).ThenInclude(pt => pt.MaintenanceTask).ThenInclude(t => t.EquipmentSystem)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<MaintenancePlan>> GetByLineAsync(Guid lineId, CancellationToken ct = default)
    {
        return await _context.Plans
            .Where(p => p.LineId == lineId)
            .AsSplitQuery()
            .Include(p => p.PlanParameters)
            .Include(p => p.Technician)
            .Include(p => p.PlanTasks).ThenInclude(pt => pt.MaintenanceTask).ThenInclude(t => t.EquipmentSystem)
            .Include(p => p.PlanValidations)
            .Include(p => p.PlanAssignments).ThenInclude(a => a.TaskExecutions).ThenInclude(e => e.MaintenanceTask)
            .Include(p => p.PlanAssignments).ThenInclude(a => a.TaskExecutions).ThenInclude(e => e.ReinspectionRequests)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<MaintenancePlan>> GetByTechnicianCreatorAsync(Guid technicianId, CancellationToken ct = default)
    {
        return await _context.Plans
            .Where(p => p.TechnicianCreatorId == technicianId)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<MaintenancePlan>> FindAsync(
        Guid? lineId, PlanStatus? status,
        Guid? techCreatorId, DateOnly? creationDate,
        CancellationToken ct = default)
    {
        var query = _context.Plans.AsQueryable();

        if (lineId.HasValue)
        {
            query = query.Where(p => p.LineId == lineId);
        }

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status);
        }

        if (techCreatorId.HasValue)
        {
            query = query.Where(p => p.TechnicianCreatorId == techCreatorId);
        }

        if (creationDate.HasValue)
        {
            query = query.Where(p => p.CreationDate == creationDate);
        }

        return await query
        .AsSplitQuery()
            .Include(p => p.Technician)
            .Include(p => p.PlanParameters)
            .Include(p => p.PlanTasks).ThenInclude(pt => pt.MaintenanceTask).ThenInclude(t => t.EquipmentSystem)
            .Include(p => p.PlanValidations)
            .Include(p => p.PlanAssignments).ThenInclude(a => a.TaskExecutions).ThenInclude(e => e.MaintenanceTask)
            .Include(p => p.PlanAssignments).ThenInclude(a => a.TaskExecutions).ThenInclude(e => e.ReinspectionRequests)
        .ToListAsync(ct);
    }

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