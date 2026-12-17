using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Web.Client.Services.ReportsService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.ReportsService;

/// <summary>
/// Data access used by the reports page.
/// Implemented by the real HTTP service and by a fake used while the backend is not ready.
/// All report methods throw <see cref="UnauthorizedAccessException"/> when the report endpoint
/// answers 401 (a technician without access to the line), and
/// <see cref="HttpRequestException"/> on any other failure.
/// </summary>
public interface IReportsService
{
    /// <summary>Loads the lines visible to the user, for the filters (LIN-1).</summary>
    Task<IReadOnlyList<LineSummaryDto>> LoadLinesAsync(CancellationToken ct = default);

    /// <summary>
    /// Plans created in a line, with creator name and parameters (REP-1). RF-27.
    /// Also used to choose a plan for the performance report.
    /// </summary>
    Task<IReadOnlyList<PlanReportModel>> LoadLinePlansAsync(Guid lineId, CancellationToken ct = default);

    /// <summary>
    /// Most executed tasks of a line, with system name and execution count (REP-2, one row per execution). RF-18.
    /// </summary>
    Task<IReadOnlyList<ExecutedTaskModel>> LoadMostExecutedTasksAsync(
        Guid lineId, int top = 10, CancellationToken ct = default);

    /// <summary>
    /// Compliance of each operator in a plan, broken down by criticality (REP-4). RF-20.
    /// </summary>
    Task<IReadOnlyList<OperatorPerformanceModel>> LoadOperatorPerformanceAsync(
        Guid lineId, Guid planId, CancellationToken ct = default);

    /// <summary>
    /// Task distribution by system and criticality of the plans of each line (REP-5, matched with REP-1). RF-21, RF-27.
    /// </summary>
    Task<IReadOnlyList<LinePlanComparisonModel>> LoadPlanComparisonAsync(
        IReadOnlyList<Guid> lineIds, CancellationToken ct = default);

    /// <summary>
    /// Compliance rate per criticality level for each line (REP-6). RF-22.
    /// </summary>
    Task<IReadOnlyList<LineCorrelationModel>> LoadCriticalityCorrelationAsync(
        IReadOnlyList<Guid> lineIds, CancellationToken ct = default);

    /// <summary>
    /// Tasks with the highest non-compliance rate among the given lines,
    /// with line and technician names (REP-6, REP-7). RF-22.
    /// </summary>
    Task<IReadOnlyList<NonComplianceTaskModel>> LoadTopNonComplianceTasksAsync(
        IReadOnlyList<Guid> lineIds, int top = 10, CancellationToken ct = default);

    /// <summary>
    /// Per shift, compliance of the operators who requested a reinspection
    /// against the shift average (REP-8, REP-1, REP-4). RF-22.
    /// </summary>
    Task<IReadOnlyList<ShiftReinspectionModel>> LoadReinspectionComparisonAsync(
        Guid lineId, CancellationToken ct = default);
}