namespace IndustrialPlanGenerator.Data.Postgres.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Data.Postgres;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// PostgreSQL implementation of <see cref="IEquipmentSystemRepository"/>.
/// </summary>
public class EquipmentSystemRepository : IEquipmentSystemRepository
{
    private readonly AppDbContext _db;

    /// <summary>
    /// Initializes a new instance.
    /// </summary>
    public EquipmentSystemRepository(AppDbContext dbContext)
    {
        _db = dbContext;
    }

    /// <inheritdoc />
    public async Task AddAsync(EquipmentSystem equipment, CancellationToken ct = default)
    {
        await _db.EquipmentSystems.AddAsync(equipment, ct);
    }

    /// <inheritdoc />
    public async Task<EquipmentSystem?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.EquipmentSystems
            .AsSplitQuery()
            .Include(e => e.Sensors)
            .Include(e => e.MaintenanceTasks)
            .FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EquipmentSystem>> GetByLineaAsync(Guid lineId, CancellationToken ct = default)
    {
        return await _db.EquipmentSystems
            .Where(e => e.LineId == lineId)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public void Remove(EquipmentSystem equipment)
    {
        _db.EquipmentSystems.Remove(equipment);
    }

    /// <inheritdoc />
    public void Update(EquipmentSystem equipment)
    {
        _db.EquipmentSystems.Update(equipment);
    }
}