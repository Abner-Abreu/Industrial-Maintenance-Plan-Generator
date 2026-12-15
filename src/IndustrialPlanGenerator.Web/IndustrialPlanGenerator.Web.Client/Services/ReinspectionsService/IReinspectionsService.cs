using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Reinspection;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Services.ReInspectionsService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.ReInspectionsService;

/// <summary>
/// Data access used by the reinspections page (RF-15, RF-16).
/// Operators request reinspections, technicians record their manual result,
/// and plant managers and administrators consult them.
/// </summary>
public interface IReInspectionsService
{
    /// <summary>
    /// Loads the reinspections that match the filter (REI-2).
    /// Task, line and support technician texts are resolved when available to the current user.
    /// </summary>
    /// <param name="filter">Optional filter; when null, no filter is applied.</param>
    /// <param name="ct"></param>
    Task<IReadOnlyList<ReinspectionItem>> LoadReinspectionsAsync(
        ReinspectionFilterDto? filter = null, CancellationToken ct = default);

    /// <summary>
    /// Loads the detail of a reinspection (REI-3).
    /// Throws <see cref="HttpRequestException"/> with 404 when the reinspection does not exist,
    /// or 401 when the user is not allowed to see it (this must not sign the user out).
    /// </summary>
    Task<ReinspectionItem> LoadReinspectionAsync(Guid reinspectionId, CancellationToken ct = default);

    /// <summary>
    /// Loads the lines visible to the current user (LIN-1).
    /// Used by the line filter and as the first step of a new request.
    /// </summary>
    Task<IReadOnlyList<LineSummaryDto>> LoadLinesAsync(CancellationToken ct = default);

    /// <summary>
    /// Loads the executions of the current operator that can be reinspected on a line (EJE-1).
    /// Operator only.
    /// </summary>
    /// <remarks>
    /// Current business rule: only executions with <c>compliance == false</c> can be reinspected.
    /// The implementation must filter out the rest.
    /// </remarks>
    /// <param name="lineId">Selected line.</param>
    /// <param name="ct"></param>
    Task<IReadOnlyList<ExecutionOption>> LoadReinspectableExecutionsAsync(
        Guid lineId, CancellationToken ct = default);

    /// <summary>
    /// Loads the technicians authorized on a line (USR-8).
    /// Used to choose the optional support technician and by the technician filter.
    /// Any technician can support several reinspections.
    /// Throws <see cref="HttpRequestException"/> with 403 when the user has no access to the line,
    /// or 404 when the line does not exist.
    /// </summary>
    Task<IReadOnlyList<LineTechnicianDto>> LoadLineTechniciansAsync(
        Guid lineId, CancellationToken ct = default);

    /// <summary>
    /// Loads the operators for the operator filter (USR-1 filtered by role and line).
    /// Administrator only.
    /// Throws <see cref="HttpRequestException"/> with 403 for any other role.
    /// </summary>
    /// <param name="lineId">Optional line; when null, operators of all lines are returned.</param>
    /// <param name="ct"></param>
    Task<IReadOnlyList<UserSummaryDto>> LoadOperatorsAsync(
        Guid? lineId = null, CancellationToken ct = default);

    /// <summary>
    /// Requests a reinspection (REI-1, RF-15). Operator only.
    /// Throws <see cref="HttpRequestException"/> with 404 when the execution or task does not exist,
    /// or 422 when the request is rejected (the execution does not belong to the operator,
    /// or the support technician is not authorized on the line).
    /// </summary>
    /// <remarks>
    /// The API currently does not return the 422: a rejected request falls through to 201.
    /// The implementation must treat a 201 without a reinspection in its body as a rejection.
    /// </remarks>
    /// <returns>The newly created reinspection.</returns>
    Task<ReinspectionItem> CreateReinspectionAsync(
        ReinspectionCreateDto request, CancellationToken ct = default);

    /// <summary>
    /// Updates the status of a reinspection. The status can only move forward:
    /// Pending, InProgress, Completed.
    /// Throws <see cref="HttpRequestException"/> with 404 when the reinspection does not exist,
    /// or 422 when the status change is not allowed.
    /// </summary>
    /// <remarks>
    /// Backend gap: this operation is required, but the API does not implement it yet
    /// (reported to the backend owner). Only the mock service supports it for now.
    /// </remarks>
    Task UpdateStatusAsync(
        Guid reinspectionId, ReinspectionStatus status, CancellationToken ct = default);

    /// <summary>
    /// Records the manual result of a reinspection (REI-4, RF-16). Technician only.
    /// The API returns no body, so the caller reloads the reinspection to show its new state.
    /// Throws <see cref="HttpRequestException"/> with 404 when the reinspection does not exist,
    /// or 401 when the technician is not allowed to record it, for example when they are
    /// its support technician (this must not sign the user out).
    /// </summary>
    Task RecordResultAsync(
        Guid reinspectionId, ReinspectionResultDto result, CancellationToken ct = default);
}