namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Entities;

/// <summary>
/// Repository for shift entities.
/// </summary>
public interface IShiftRepository
{
    /// <summary>
    /// Gets a shift by its identifier.
    /// </summary>
    Task<Shift?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all shifts.
    /// </summary>
    Task<IReadOnlyList<Shift>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Adds a new shift.
    /// </summary>
    Task AddAsync(Shift shift, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing shift.
    /// </summary>
    void Update(Shift shift);

    /// <summary>
    /// Removes a shift.
    /// </summary>
    void Remove(Shift shift);
}