namespace IndustrialPlanGenerator.Data.Postgres.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Data.Postgres;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// PostgreSQL implementation of <see cref="IUserRepository"/>.
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes a new instance.
    /// </summary>
    public UserRepository(AppDbContext db) => _context = db;

    // User
    /// <inheritdoc />
    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return _context.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    /// <inheritdoc />
    public Task<User?> GetByUserNameAsync(string userName, CancellationToken ct = default)
    {
        return _context.Users.FirstOrDefaultAsync(u => u.Name == userName, ct);
    }

    /// <inheritdoc />
    public Task<bool> IsUserNameExistingAsync(string userName, CancellationToken ct = default) 
    {
        return _context.Users.AnyAsync(u => u.Name == userName, ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(User user, CancellationToken ct = default)
    {
        await _context.Users.AddAsync(user, ct);
    }

    /// <inheritdoc />
    public void Remove(User user) 
    {
        user.IsDeleted = true;
        _context.Users.Update(user);
    }

    /// <inheritdoc />
    public void Update(User user)
    {
        _context.Users.Update(user);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default)
    {
        return _context.Users
            .ToListAsync(ct)
            .ContinueWith(t => (IReadOnlyList<User>)t.Result, ct);
    }

    /// <inheritdoc />
    public Task<UserRole?> GetRoleAsync(Guid id, CancellationToken ct = default)
    {
        return _context.Users
            .Where(u => u.Id == id)
            .Select(u => (UserRole?)u.Role)
            .FirstOrDefaultAsync(ct);
    }

    // PlantManager
    /// <inheritdoc />
    public Task<PlantManager?> GetPlantManagerAsync(Guid id, CancellationToken ct = default)
    {
        return _context.PlantManagers.FirstOrDefaultAsync(pm => pm.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task AddPlantManagerAsync(PlantManager manager, CancellationToken ct = default)
    {
        await _context.PlantManagers.AddAsync(manager, ct);
    }

    /// <inheritdoc />
    public void RemovePlantManager(PlantManager manager)
    {
        manager.IsDeleted = true;
        _context.PlantManagers.Update(manager);
    }
    
    // Administrator
    /// <inheritdoc />
    public Task<Administrator?> GetAdministratorAsync(Guid id, CancellationToken ct = default)
    {
        return _context.Administrators.FirstOrDefaultAsync(a => a.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task AddAdministratorAsync(Administrator admin, CancellationToken ct = default)
    {
        await _context.Administrators.AddAsync(admin, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<User>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<User> Items, int TotalCount)> SearchAsync(
        UserRole? role, Guid? lineId, string? text, int page, int pageSize, CancellationToken ct = default)
    {
        IQueryable<User> query = _context.Users.AsNoTracking();

        if (role is not null)
        {
            var wantedRole = role.Value;
            query = query.Where(u => u.Role == wantedRole);
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            var pattern = $"%{EscapeLike(text.Trim())}%";
            query = query.Where(u => EF.Functions.ILike(u.Name, pattern, "\\"));
        }

        if (lineId is not null)
        {
            var wantedLine = lineId.Value;
            // Usuario y registro de rol comparten Id: técnicos por TechnicianLines, operarios por OperatorLines.
            query = query.Where(u =>
                _context.TechnicianLines.Any(tl => tl.TechnicianId == u.Id && tl.LineId == wantedLine) ||
                _context.OperatorLines.Any(ol => ol.OperatorId == u.Id && ol.LineId == wantedLine));
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(u => u.Name)
            .ThenBy(u => u.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}