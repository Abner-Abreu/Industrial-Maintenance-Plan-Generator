namespace IndustrialPlanGenerator.Data.Postgres.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// PostgreSQL implementation of <see cref="IShiftRepository"/>.
/// </summary>
public class ShiftRepository : IShiftRepository
{
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes a new instance.
    /// </summary>
    public ShiftRepository(AppDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<Shift?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Shifts
            .AsSplitQuery()
            .Include(s => s.Operators)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Shift>> GetAllAsync(CancellationToken ct = default)
    {
        return await _context.Shifts
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(Shift shift, CancellationToken ct = default)
    {
        await _context.Shifts.AddAsync(shift, ct);
    }

    /// <inheritdoc />
    public void Update(Shift shift)
    {
        _context.Shifts.Update(shift);
    }

    /// <inheritdoc />
    public void Remove(Shift shift)
    {
        _context.Shifts.Remove(shift);
    }
}