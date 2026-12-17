namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Entities;

public interface IAdministratorRepository
{
    /// <summary>
    /// Gets an administrator by identifier.
    /// </summary>
    Task<Administrator?> GetByIdAsync(Guid id, CancellationToken ct = default);
    
    /// <summary>
    /// Adds an administrator.
    /// </summary>
    Task AddAsync(Administrator administrator, CancellationToken ct = default);

    /// <summary>
    /// Updates an administrator.
    /// </summary>
    void Update(Administrator administrator);

    /// <summary>
    /// Removes an administrator.
    /// </summary>
    void Remove(Administrator administrator);

}