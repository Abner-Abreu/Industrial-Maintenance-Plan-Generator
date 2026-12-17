namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Repository for technician entities.
/// </summary>
public interface ITechnicianRepository
{
    /// <summary>
    /// Gets a technician by its identifier.
    /// </summary>
    Task<Technician?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets a technician with its line assignments.
    /// </summary>
    Task<Technician?> GetWithLineAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Checks if a technician has the required permission on a line.
    /// </summary>
    Task<bool> IsAuthorizedInLineAsync(Guid technicianId, Guid lineaId, TechnicianPermission permiso, CancellationToken ct = default);

    /// <summary>
    /// Gets all technicians assigned to a production line.
    /// </summary>
    Task<IReadOnlyList<Technician>> GetByLineAsync(Guid lineaId, CancellationToken ct = default);

    /// <summary>
    /// Adds a new technician.
    /// </summary>
    Task AddAsync(Technician technician, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing technician.
    /// </summary>
    void Update(Technician technician);

    /// <summary>
    /// Removes a technician.
    /// </summary>
    void Remove(Technician technician);
}