namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Repository for user entities.
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Gets a user by its identifier.
    /// </summary>
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets a user by username.
    /// </summary>
    Task<User?> GetByUserNameAsync(string userName, CancellationToken ct = default);

    /// <summary>
    /// Gets all users.
    /// </summary>
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Gets users by their identifiers.
    /// </summary>
    Task<IReadOnlyList<User>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <summary>
    /// Checks if a username already exists.
    /// </summary>
    Task<bool> IsUserNameExistingAsync(string userName, CancellationToken ct = default);

    /// <summary>
    /// Gets the role of a user.
    /// </summary>
    Task<UserRole?> GetRoleAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Adds a new user.
    /// </summary>
    Task AddAsync(User user, CancellationToken ct = default);

    /// <summary>
    /// Searches users with optional filters and pagination, ordered by name.
    /// </summary>
    /// <param name="role">Filter by user role.</param>
    /// <param name="lineId">Include technicians and operators with this line assigned.</param>
    /// <param name="text">Search within name case-insensitively.</param>
    /// <param name="page">Page number (1-based).</param>
    /// <param name="pageSize">Page size.</param>
    /// <returns>The page of users and the total count.</returns>
    Task<(IReadOnlyList<User> Items, int TotalCount)> SearchAsync(
        UserRole? role, Guid? lineId, string? text, int page, int pageSize, CancellationToken ct = default);

    // PlantManager
    /// <summary>
    /// Gets a plant manager by identifier.
    /// </summary>
    Task<PlantManager?> GetPlantManagerAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Adds a plant manager.
    /// </summary>
    Task AddPlantManagerAsync(PlantManager manager, CancellationToken ct = default);

    /// <summary>
    /// Removes a plant manager.
    /// </summary>
    void RemovePlantManager(PlantManager manager);

    // Administrator
    /// <summary>
    /// Gets an administrator by identifier.
    /// </summary>
    Task<Administrator?> GetAdministratorAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Adds an administrator.
    /// </summary>
    Task AddAdministratorAsync(Administrator admin, CancellationToken ct = default);

    /// <summary>
    /// Updates a user.
    /// </summary>
    void Update(User user);

    /// <summary>
    /// Removes a user.
    /// </summary>
    void Remove(User user);
}