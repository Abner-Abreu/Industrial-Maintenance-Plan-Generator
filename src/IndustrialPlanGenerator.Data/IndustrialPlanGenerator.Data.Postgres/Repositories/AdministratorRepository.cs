namespace IndustrialPlanGenerator.Data.Postgres.Repositories;

using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Data.Postgres;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// PostgreSQL implementation of <see cref="IAdministratorRepository"/>.
/// </summary>
public class AdministratorRepository: IAdministratorRepository
{
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes a new instance.
    /// </summary>
    public AdministratorRepository(AppDbContext dbContext) => _context = dbContext;

    /// <inheritdoc />
    public async Task AddAsync(Administrator administrator, CancellationToken ct = default)
    {
        await _context.Administrators.AddAsync(administrator,ct);
    }

    /// <inheritdoc />
    public Task<Administrator?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return _context.Administrators.FirstOrDefaultAsync(a => a.Id == id,ct);
    }

    /// <inheritdoc />
    public void Remove(Administrator administrator)
    {
        administrator.IsDeleted = true;
        _context.Administrators.Update(administrator);
    }

    /// <inheritdoc />
    public void Update(Administrator administrator)
    {
        _context.Administrators.Update(administrator);
    }
}