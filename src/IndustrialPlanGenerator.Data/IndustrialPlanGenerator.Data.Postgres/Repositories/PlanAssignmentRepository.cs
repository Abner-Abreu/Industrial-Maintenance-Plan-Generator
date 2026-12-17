namespace IndustrialPlanGenerator.Data.Postgres.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Data.Postgres;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// PostgreSQL implementation of <see cref="IPlanAssignmentRepository"/>.
/// </summary>
public class PlanAssignmentRepository : IPlanAssignmentRepository
{
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes a new instance.
    /// </summary>
    public PlanAssignmentRepository(AppDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<PlanAssignment?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.PlanAssignments
            .AsSplitQuery()
            .Include(a => a.MaintenancePlan).ThenInclude(e => e.PlanTasks)
            .Include(a => a.TaskExecutions).ThenInclude(e => e.MaintenanceTask)
            .Include(a => a.TaskExecutions).ThenInclude(e => e.ReinspectionRequests)
            .FirstOrDefaultAsync(a => a.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PlanAssignment>> GetByOperatorAsync(Guid operatorId, CancellationToken ct = default)
    {
        return await _context.PlanAssignments
            .AsSplitQuery()
            .Include(a => a.MaintenancePlan)
            .Include(a => a.TaskExecutions).ThenInclude(e => e.MaintenanceTask)
            .Where(a => a.OperatorId == operatorId)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PlanAssignment>> GetByPlanAsync(Guid planId, CancellationToken ct = default)
    {
        return await _context.PlanAssignments
            .AsSplitQuery()
            .Include(a => a.TaskExecutions).ThenInclude(e => e.MaintenanceTask)
            .Where(a => a.PlanId == planId)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PlanAssignment>> FindAsync(Guid? id, Guid? planId, Guid? operatorId, Guid? lineId, DateOnly?  date, CancellationToken ct = default)
    {
        var query = _context.PlanAssignments.AsQueryable();

        if (id.HasValue)
        {
            query = query.Where(pa => pa.Id == id);
        }

        if (planId.HasValue)
        {
            query = query.Where(pa => pa.PlanId == planId);
        }

        if (operatorId.HasValue)
        {
            query = query.Where(pa => pa.OperatorId == operatorId);
        }

        if (lineId.HasValue)
        {
            query = query.Where(pa => pa.MaintenancePlan.LineId == lineId);
        }

        if (date.HasValue)
        {
            query = query.Where(pa => pa.AssignmentDate == date);
        }

        return await query.ToListAsync(ct);
    }

    // RI-35
    public async Task<bool> IsThereAssignmentAsync(Guid planId, Guid operatorId, CancellationToken ct = default)
    {
        return await _context.PlanAssignments
            .AnyAsync(a => a.PlanId == planId && a.OperatorId == operatorId, ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(PlanAssignment assignment, CancellationToken ct = default)
    {
        await _context.PlanAssignments.AddAsync(assignment, ct);
    }

    /// <inheritdoc />
    public void Update(PlanAssignment assignment)
    {
        _context.PlanAssignments.Update(assignment);
    }

    /// <inheritdoc />
    public void Remove(PlanAssignment assignment)
    {
        _context.PlanAssignments.Remove(assignment);
    }
}