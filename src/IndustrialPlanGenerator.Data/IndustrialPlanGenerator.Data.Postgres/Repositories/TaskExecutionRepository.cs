namespace IndustrialPlanGenerator.Data.Postgres.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// PostgreSQL implementation of <see cref="ITaskExecutionRepository"/>.
/// </summary>
public class TaskExecutionRepository : ITaskExecutionRepository
{
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes a new instance.
    /// </summary>
    public TaskExecutionRepository(AppDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<TaskExecution?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.TaskExecutions
            .AsSplitQuery()
            .Include(e => e.MaintenanceTask).ThenInclude(t => t.EquipmentSystem)
            .Include(e => e.ReinspectionRequests)
            .Include(e => e.PlanAssignment).ThenInclude(a => a.MaintenancePlan)
            .Include(e => e.PlanAssignment).ThenInclude(a => a.Operator)

            .FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TaskExecution>> GetByAssigmentAsync(Guid assignmentId, CancellationToken ct = default)
    {
        return await _context.TaskExecutions
            .AsSplitQuery()
            .Include(e => e.MaintenanceTask).ThenInclude(t => t.EquipmentSystem)
            .Include(e => e.ReinspectionRequests)
            .Where(e => e.AssignmentId == assignmentId)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<bool> IsThereUnfulfilledExecutionAsync(Guid executionId, CancellationToken ct = default)
    {
        return await _context.TaskExecutions
            .AnyAsync(t => t.Id == executionId && !t.Completed, ct);
    }

    public async Task<IReadOnlyList<TaskExecution>> GetByLineAsync(Guid lineId, CancellationToken ct = default)
    {
        return await _context.TaskExecutions
            .AsSplitQuery()
            .Include(e => e.MaintenanceTask).ThenInclude(t => t.EquipmentSystem)
            .Where(e => e.PlanAssignment.MaintenancePlan.LineId == lineId)
            .ToListAsync(ct);
    }

    public async Task AddAsync(TaskExecution execution, CancellationToken ct = default)
    {
        await _context.TaskExecutions.AddAsync(execution, ct);
    }

    /// <inheritdoc />
    public void Update(TaskExecution execution)
    {
        _context.TaskExecutions.Update(execution);
    }
}