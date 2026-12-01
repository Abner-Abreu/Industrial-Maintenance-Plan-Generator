namespace IndustrialPlanGenerator.Data.Postgres.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Data.Postgres;
using Microsoft.EntityFrameworkCore;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// PostgreSQL implementation of <see cref="IReinspectionRequestRepository"/>.
/// </summary>
public class ReinspectionRequestRepository : IReinspectionRequestRepository
{
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes a new instance.
    /// </summary>
    public ReinspectionRequestRepository(AppDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<ReinspectionRequest?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.ReinspectionRequests
            .FirstOrDefaultAsync(r => r.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReinspectionRequest>> GetByOperatorAsync(Guid operatorId, CancellationToken ct = default)
    {
        return await _context.ReinspectionRequests
            .Where(r => r.OperatorId == operatorId)
            .ToListAsync(ct);
    }
    
    public async Task<IReadOnlyList<ReinspectionRequest>> FindAsync(Guid? lineId, Guid? operatorId, Guid? techId, ReinspectionStatus? status, CancellationToken ct = default)
    {
        var reinspection = _context.ReinspectionRequests.AsQueryable();

        if (lineId.HasValue)
        {
            reinspection.Where(r => r.TaskExecution.PlanAssignment.MaintenancePlan.LineId == lineId);
        }

        if (operatorId.HasValue)
        {
            reinspection.Where(r => r.OperatorId == operatorId);
        }

        if (techId.HasValue)
        {
            reinspection.Where(r => r.SupportTechnicianId == techId);
        }

        if (status.HasValue)
        {
            reinspection.Where(r => r.Status == status);
        }

        return await reinspection.ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(ReinspectionRequest request, CancellationToken ct = default)
    {
        await _context.ReinspectionRequests.AddAsync(request, ct);
    }

    /// <inheritdoc />
    public void Update(ReinspectionRequest request)
    {
        _context.ReinspectionRequests.Update(request);
    }

}