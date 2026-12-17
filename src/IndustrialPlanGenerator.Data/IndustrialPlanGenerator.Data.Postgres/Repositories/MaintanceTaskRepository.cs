namespace IndustrialPlanGenerator.Data.Postgres.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Data.Postgres;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// PostgreSQL implementation of <see cref="IMaintenanceTaskRepository"/>.
/// </summary>
public class MaintenanceTaskRepository : IMaintenanceTaskRepository
{
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes a new instance.
    /// </summary>
    public MaintenanceTaskRepository(AppDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<MaintenanceTask?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Tasks
            .AsSplitQuery()
            .Include(t => t.EquipmentSystem).ThenInclude(e => e.ProductionLine)
            .Include(t => t.PlanTasks).ThenInclude(e => e.MaintenancePlan)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<bool> IsActiveTaskDuplicatedAsync(
        string description, Guid equipmentId,
        MaintenanceType type, Criticality criticality,
        CancellationToken ct = default)
    {
        return await _context.Tasks
            .AnyAsync(t =>
                t.Description == description &&
                t.EquipmentSystem.Id == equipmentId &&
                t.Type == type &&
                t.Criticality == criticality &&
                t.Status == TaskStatus.Active, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<MaintenanceTask>> FindAsync(
        Guid? equipmentId, Guid? lineId,
        MaintenanceType? type, Criticality? criticality,
        CancellationToken ct = default)
    {
        var query = _context.Tasks
            .Where(t => t.Status == TaskStatus.Active);

        if (equipmentId.HasValue)
        {
            query = query.Where(t => t.EquipmentSystem.Id == equipmentId);
        }

        if (lineId.HasValue)
        {
            query = query.Where(t => t.EquipmentSystem.ProductionLine.Id == lineId);
        }

        if (type.HasValue)
        {
            query = query.Where(t => t.Type == type);
        }

        if (criticality.HasValue)
        {
            query = query.Where(t => t.Criticality == criticality);
        }

        return await query
        .AsSplitQuery()
        .Include(t => t.EquipmentSystem).ThenInclude(e => e.ProductionLine)
        .Include(t => t.PlanTasks).ThenInclude(e => e.MaintenancePlan)
        .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<MaintenanceTask>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
    {
        return await _context.Tasks
            .Where(t => ids.Contains(t.Id))
            .AsSplitQuery()
            .Include(t => t.EquipmentSystem).ThenInclude(e => e.ProductionLine)
            .Include(t => t.PlanTasks).ThenInclude(e => e.MaintenancePlan)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(MaintenanceTask task, CancellationToken ct = default)
    {
        await _context.Tasks.AddAsync(task, ct);
    }

    /// <inheritdoc />
    public void Update(MaintenanceTask task)
    {
        _context.Tasks.Update(task);
    }

    /// <inheritdoc />
    public void Remove(MaintenanceTask task)
    {
        _context.Tasks.Remove(task);
    }
}