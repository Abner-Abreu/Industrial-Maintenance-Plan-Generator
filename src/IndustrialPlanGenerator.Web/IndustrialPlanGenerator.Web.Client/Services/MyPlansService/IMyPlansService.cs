using IndustrialPlanGenerator.Web.Client.Components.Table;
using IndustrialPlanGenerator.Web.Client.Models;
using IndustrialPlanGenerator.Web.Client.Services.MyPlansService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.MyPlansService;

/// <summary>
/// Contract for the My Plans &amp; Execution page (issue #47).
/// Lets the signed-in operator list the plans assigned to them, inspect the tasks
/// of each plan and record their execution (RF-14).
/// </summary>
public interface IMyPlansService
{
    /// <summary>
    /// Loads the plans assigned to the signed-in operator, each one with its tasks
    /// ordered by sequence and the executions recorded for every task.
    /// </summary>
    /// <param name="ct">Token used to cancel the request when the page is left.</param>
    Task<ServiceResult<IReadOnlyList<MyPlanItem>>> LoadMyPlansAsync(CancellationToken ct = default);

    /// <summary>
    /// Records the execution of a plan task (RF-14). The execution date is set by the server.
    /// </summary>
    /// <param name="assignmentId">Assignment the task belongs to.</param>
    /// <param name="taskId">Task being executed.</param>
    /// <param name="completed">Whether the task was completed.</param>
    /// <param name="observations">Observations written by the operator.</param>
    /// <param name="ct">Token used to cancel the request.</param>
    /// <returns>The execution confirmed by the server.</returns>
    Task<ServiceResult<TaskExecutionItem>> RecordExecutionAsync(
        Guid assignmentId,
        Guid taskId,
        bool completed,
        string observations,
        CancellationToken ct = default);

    /// <summary>
    /// Exports the executions table to PDF (RF-23).
    /// </summary>
    /// <param name="snapshot">Visible rows and columns of the table, with its current order.</param>
    /// <param name="title">Title shown in the exported document.</param>
    /// <param name="ct">Token used to cancel the request.</param>
    /// <returns>The PDF file content.</returns>
    Task<ServiceResult<byte[]>> ExportExecutionsPdfAsync(
        TableSnapshot snapshot,
        string title,
        CancellationToken ct = default);
}
