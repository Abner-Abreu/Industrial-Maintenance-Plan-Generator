using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Web.Client.Models;
using IndustrialPlanGenerator.Web.Client.Services.PlanGeneratorService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.PlanGeneratorService;

/// <summary>
/// Data access for the Plan Generator page (issue #43, RF-09 and RF-10).
/// Lets the signed-in technician choose one of their generation lines, inspect its
/// task pool, preview the plan selected by the algorithm and save it.
/// </summary>
public interface IPlanGeneratorService
{
    /// <summary>
    /// Loads the lines where the signed-in technician is allowed to generate plans (RI-33).
    /// </summary>
    /// <remarks>
    /// Endpoints: LIN-1 for the lines and USR-2 for the technician's per-line permission.
    /// Lines whose permission is not <c>Generate</c> are excluded, so the page never
    /// offers a line that PLN-1 or PLN-2 would reject with 401.
    /// </remarks>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The generation lines, or an empty list when the technician has none.</returns>
    Task<ServiceResult<IReadOnlyList<LineSummaryDto>>> GetLinesAsync(CancellationToken ct = default);

    /// <summary>
    /// Loads the task pool and the systems of a line.
    /// </summary>
    /// <remarks>
    /// Endpoints: TAR-1 for the tasks and SIS-1 for the systems. Task system identifiers
    /// are resolved to display names here, because the task endpoints only return the id.
    /// </remarks>
    /// <param name="lineId">Line selected by the technician.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The tasks with resolved system names and the systems of the line.</returns>
    Task<ServiceResult<LineContext>> GetLineContextAsync(Guid lineId, CancellationToken ct = default);

    /// <summary>
    /// Runs the generation preview without saving anything (PLN-1).
    /// </summary>
    /// <remarks>
    /// The implementation validates the request before calling the API. API failures are
    /// returned as a failed <see cref="ServiceResult{T}"/>: 400 for invalid parameters,
    /// 401 when the technician cannot generate on the line and 422 when the line has no tasks.
    /// </remarks>
    /// <param name="request">Line, parameters, checked tasks and strategy.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The selected tasks and the criteria verdict.</returns>
    Task<ServiceResult<PlanPreview>> PreviewAsync(
        PlanGenerationRequest request, CancellationToken ct = default);

    /// <summary>
    /// Creates the plan with the same request that produced the preview (PLN-2).
    /// </summary>
    /// <remarks>
    /// API failures are returned as a failed <see cref="ServiceResult{T}"/> with the same
    /// meaning as in <see cref="PreviewAsync"/>.
    /// </remarks>
    /// <param name="request">Line, parameters, checked tasks and strategy.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created plan, including its id, creation date and criteria verdict.</returns>
    Task<ServiceResult<PlanDto>> CreateAsync(
        PlanGenerationRequest request, CancellationToken ct = default);
}
