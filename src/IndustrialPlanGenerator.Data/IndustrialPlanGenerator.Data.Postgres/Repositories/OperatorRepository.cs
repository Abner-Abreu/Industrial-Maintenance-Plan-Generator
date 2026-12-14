namespace IndustrialPlanGenerator.Data.Postgres.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Data.Postgres;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// PostgreSQL implementation of <see cref="IOperatorRepository"/>.
/// </summary>
public class OperatorRepository : IOperatorRepository
{
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes a new instance.
    /// </summary>
    public OperatorRepository(AppDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<Operator?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Operators
        .AsSplitQuery()
        .Include(o => o.ReinspectionRequests)
        .FirstOrDefaultAsync(o => o.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<Operator?> GetWithShiftAndLinesAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Operators
            .AsSplitQuery()
            .Include(o => o.Shift)
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Operator>> GetByLineAsync(Guid lineId, CancellationToken ct = default)
    {
        return await _context.Operators
            .AsSplitQuery()
            .Include(o => o.Lines)
            .Where(o => o.Lines.Any(l => l.LineId == lineId))
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(Operator Operator, CancellationToken ct = default)
    {
        await _context.Operators.AddAsync(Operator, ct);
    }

    /// <inheritdoc />
    public void Update(Operator Operator)
    {
        _context.Operators.Update(Operator);
    }

    /// <inheritdoc />
    public void Remove(Operator Operator)
    {
        Operator.IsDeleted = true;
        _context.Operators.Update(Operator);
    }
}