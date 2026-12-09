using IndustrialPlanGenerator.Services.Contracts.Catalogs;
using IndustrialPlanGenerator.Services.Contracts.Common;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.UserAdminService;

/// <summary>
/// Data access used by the user administration page.
/// Implemented by the real HTTP service (split into partial classes by domain:
/// users, lines and catalogs) and can also be implemented by a fake for offline development.
/// </summary>
public interface IUserAdminService
{
    /// <summary>
    /// Retrieves a paginated list of users based on optional filters.
    /// </summary>
    Task<ServiceResult<PagedResult<UserSummaryDto>>> GetUsersAsync(
        string? role = null,
        Guid? lineId = null,
        string? text = null,
        int page = 1,
        int size = 20,
        string? order = null,
        string? direction = null);

    /// <summary>
    /// Retrieves the full details of a specific user.
    /// </summary>
    Task<ServiceResult<UserDetailDto>> GetUserByIdAsync(Guid id);

    /// <summary>
    /// Creates a new user in the system.
    /// </summary>
    Task<ServiceResult<UserDetailDto>> CreateUserAsync(CreateUserRequest request);

    /// <summary>
    /// Updates the basic data of an existing user.
    /// </summary>
    Task<ServiceResult<UserDetailDto>> UpdateUserAsync(Guid id, UpdateUserRequest request);

    /// <summary>
    /// Deactivates a user (logical delete) so they can no longer access the system.
    /// </summary>
    Task<ServiceResult<bool>> DeactivateUserAsync(Guid id);

    /// <summary>
    /// Updates the lines assigned to a technician, including their specific permissions.
    /// </summary>
    Task<ServiceResult<bool>> SetTechnicianLinesAsync(Guid id, SetTechnicianLinesRequest request);

    /// <summary>
    /// Updates the lines assigned to an operator.
    /// </summary>
    Task<ServiceResult<bool>> SetOperatorLinesAsync(Guid id, SetOperatorLinesRequest request);

    /// <summary>
    /// Retrieves the list of all production lines.
    /// </summary>
    Task<ServiceResult<List<LineSummaryDto>>> GetLinesAsync();

    /// <summary>
    /// Retrieves the list of available work shifts.
    /// </summary>
    Task<ServiceResult<List<ShiftDto>>> GetShiftsAsync();
}
