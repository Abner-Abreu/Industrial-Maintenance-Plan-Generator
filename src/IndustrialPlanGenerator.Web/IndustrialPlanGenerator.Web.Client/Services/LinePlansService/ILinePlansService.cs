using IndustrialPlanGenerator.Web.Client.Components.Table;
using IndustrialPlanGenerator.Web.Client.Models;
using IndustrialPlanGenerator.Web.Client.Services.LinePlansService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.LinePlansService;

/// <summary>
/// Contract for the Line Plans &amp; Traceability page (issue #44, RF-11, RF-17, RF-23 and RF-29).
/// Lets technicians and plant managers browse the maintenance plans of a production line,
/// inspect a plan with its tasks and follow the complete traceability chain of the plan.
/// </summary>
public interface ILinePlansService
{
    /// <summary>
    /// Loads the production lines visible to the current user (LIN-1) and the maintenance
    /// plans of the selected line (PLN-3, RF-11 and RF-17), with the creator name and the
    /// generation parameters resolved for every plan.
    /// </summary>
    /// <param name="lineId">
    /// Line to list; when null, the first visible line is selected. When the user has no
    /// visible lines, the result has no selected line and no plans.
    /// </param>
    /// <param name="ct">Cancellation token for the HTTP requests.</param>
    /// <returns>The line selector options, the selected line and its plans.</returns>
    Task<ServiceResult<LinePlansView>> GetLinePlansAsync(
        Guid? lineId = null, CancellationToken ct = default);

    /// <summary>
    /// Loads the detail of a maintenance plan (PLN-4): ordered tasks with their system
    /// names, generation parameters, status and the display names of its line and creator.
    /// </summary>
    /// <param name="planId">Plan to load.</param>
    /// <param name="ct">Cancellation token for the HTTP requests.</param>
    /// <returns>The plan detail, ready to display without further lookups.</returns>
    Task<ServiceResult<PlanDetailView>> GetPlanDetailAsync(
        Guid planId, CancellationToken ct = default);

    /// <summary>
    /// Builds the full traceability history of a maintenance plan (RF-29) from its detail
    /// (PLN-4), assignments (ASG-3), executions (EJE-2), reinspections (REI-2) and
    /// validations (VAL-2).
    /// Rows follow the chain task → plan → assignment → execution → reinspection → validation,
    /// flattened per task, assignment, execution and reinspection, with all display names resolved.
    /// </summary>
    /// <param name="planId">Plan whose traceability is requested.</param>
    /// <param name="ct">Cancellation token for the HTTP requests.</param>
    /// <returns>The flattened traceability rows of the plan.</returns>
    Task<ServiceResult<PlanTraceabilityView>> GetPlanTraceabilityAsync(
        Guid planId, CancellationToken ct = default);

    /// <summary>
    /// Exports the visible table snapshot to PDF using the server-side exporter (RF-23).
    /// The snapshot preserves the filters and the column sort selected by the user.
    /// </summary>
    /// <param name="snapshot">Headers and rows in the order shown by the table.</param>
    /// <param name="title">Title printed at the top of the PDF.</param>
    /// <param name="ct">Cancellation token for the HTTP request.</param>
    /// <returns>The generated PDF bytes.</returns>
    Task<ServiceResult<byte[]>> ExportTablePdfAsync(
        TableSnapshot snapshot, string title, CancellationToken ct = default);
}
