using IndustrialPlanGenerator.Services.Contracts.PlanAssig;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Services.PlanAssignationsService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.PlanAssignationsService;

/// <summary>
/// Data access used by the assignations page (administrators).
/// Implemented by the real HTTP service and by a fake used while the backend is not ready.
/// </summary>
public interface IAssignationsService
{
    /// <summary>
    /// Loads the assignations that match the filter (ASG-3).
    /// Operator and plan creator names are already resolved in each item.
    /// </summary>
    /// <param name="filter">Optional filter; when null, all the assignations are returned.</param>
    Task<IReadOnlyList<AssignationItem>> LoadAssignationsAsync(
        AssignationFilterDto? filter = null, CancellationToken ct = default);

    /// <summary>
    /// Loads the full detail of a plan, including its tasks in order (PLN-4).
    /// Throws <see cref="HttpRequestException"/> with 404 when the plan does not exist.
    /// </summary>
    Task<PlanViewDto> LoadPlanDetailAsync(Guid planId, CancellationToken ct = default);

    /// <summary>
    /// Loads the plans that can be assigned, which are the validated ones (PLN-3).
    /// </summary>
    Task<IReadOnlyList<PlanSummary>> LoadAssignablePlansAsync(CancellationToken ct = default);

    /// <summary>
    /// Loads the operators that belong to a line (USR-1 filtered by role and line).
    /// Used to choose the operator of a new assignation.
    /// </summary>
    /// <param name="lineId">Line of the selected plan.</param>
    Task<IReadOnlyList<UserSummaryDto>> LoadLineOperatorsAsync(Guid lineId, CancellationToken ct = default);

    /// <summary>
    /// Creates an assignation (ASG-1). Administrator only.
    /// Throws <see cref="HttpRequestException"/> with 404 when the plan or the operator does not exist,
    /// 409 when the operator is already assigned to the plan,
    /// or 422 when the plan is not valid or the operator does not belong to its line.
    /// </summary>
    /// <returns>The newly created assignation.</returns>
    Task<AssignationItem> CreateAssignationAsync(AssignationCreateDto request, CancellationToken ct = default);

    /// <summary>
    /// Cancels an assignation (ASG-2). Administrator only.
    /// On success the caller removes it from its list.
    /// Throws <see cref="HttpRequestException"/> with 404 when the assignation does not exist.
    /// </summary>
    Task CancelAssignationAsync(Guid assignationId, CancellationToken ct = default);
}