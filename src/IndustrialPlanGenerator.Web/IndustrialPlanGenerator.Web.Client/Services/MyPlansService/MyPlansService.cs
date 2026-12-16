using System.Net;
using System.Net.Http.Json;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.PlanExec;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Web.Client.Components.Table;
using IndustrialPlanGenerator.Web.Client.Models;
using IndustrialPlanGenerator.Web.Client.Services.MyPlansService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.MyPlansService;

/// <summary>
/// Client service for the My Plans &amp; Execution page (issue #47).
/// Single entry point for the operator to list the plans assigned to them,
/// merge their tasks with the recorded executions and register new executions (RF-14).
/// <para>
/// Every method returns a <see cref="ServiceResult{T}"/> so the UI always receives
/// either data or a user-friendly error message. HTTP failures are translated by
/// <see cref="ApiError.HandleAsync{T}"/>.
/// </para>
/// </summary>
public sealed class MyPlansService(HttpClient http) : IMyPlansService
{
    private const string MyAssignmentsUrl = "api/mis-asignaciones";
    private const string PlansUrl = "api/planes";
    private const string AssignmentsUrl = "api/asignaciones";
    private const string LinesUrl = "api/lines";

    /// <inheritdoc />
    public async Task<ServiceResult<IReadOnlyList<MyPlanItem>>> LoadMyPlansAsync(
        CancellationToken ct = default)
    {
        try
        {
            var progressResponse = await http.GetAsync(MyAssignmentsUrl, ct);
            if (!progressResponse.IsSuccessStatusCode)
            {
                return await ApiError.HandleAsync<IReadOnlyList<MyPlanItem>>(progressResponse);
            }

            var progress = await progressResponse.Content.ReadFromJsonAsync<List<ExecProgressDto>>(
                cancellationToken: ct) ?? [];

            // Line names are resolved once for every plan assigned to the operator.
            var lineNames = await LoadLineNamesAsync(ct);

            var plans = new List<MyPlanItem>(progress.Count);
            foreach (var item in progress)
            {
                // The tasks of the plan are not part of the progress response,
                // so each assigned plan is completed with its own detail.
                var planResponse = await http.GetAsync($"{PlansUrl}/{item.assignation.planId}", ct);
                if (!planResponse.IsSuccessStatusCode)
                {
                    return await ApiError.HandleAsync<IReadOnlyList<MyPlanItem>>(planResponse);
                }

                var plan = await planResponse.Content.ReadFromJsonAsync<PlanViewDto>(
                    cancellationToken: ct);

                if (plan is null)
                {
                    continue;
                }

                plans.Add(BuildPlanItem(item, plan, lineNames));
            }

            // Newest assignments first.
            var ordered = plans.OrderByDescending(plan => plan.AssignedOn).ToList();
            return ServiceResult<IReadOnlyList<MyPlanItem>>.Success(ordered);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return ServiceResult<IReadOnlyList<MyPlanItem>>.Failure(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<TaskExecutionItem>> RecordExecutionAsync(
        Guid assignmentId,
        Guid taskId,
        bool completed,
        string observations,
        CancellationToken ct = default)
    {
        try
        {
            var request = new ExecCreateDto(taskId, completed, observations);
            using var response = await http.PostAsJsonAsync(
                $"{AssignmentsUrl}/{assignmentId}/ejecuciones", request, ct);

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                return ServiceResult<TaskExecutionItem>.Failure(
                    "This task is already recorded as completed.");
            }

            if (response.StatusCode == HttpStatusCode.UnprocessableEntity)
            {
                return ServiceResult<TaskExecutionItem>.Failure(
                    "The assignment is no longer active or the task does not belong to its plan.");
            }

            if (!response.IsSuccessStatusCode)
            {
                return await ApiError.HandleAsync<TaskExecutionItem>(response);
            }

            var created = await response.Content.ReadFromJsonAsync<PlanExecutionsDto>(
                cancellationToken: ct);

            if (created is null)
            {
                return ServiceResult<TaskExecutionItem>.Failure(
                    "The server did not return the recorded execution.");
            }

            return ServiceResult<TaskExecutionItem>.Success(
                new TaskExecutionItem(created.id, created.date, created.compliance, created.comments));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return ServiceResult<TaskExecutionItem>.Failure(ex.Message);
        }
    }

    /// <inheritdoc />
    public Task<ServiceResult<byte[]>> ExportTasksPdfAsync(
        TableSnapshot snapshot,
        string title,
        CancellationToken ct = default)
        => TablePdfRequest.ExportAsync(http, snapshot, title, ct);

    /// <summary>
    /// Loads the display name of every line visible to the signed-in operator (LIN-1).
    /// When the lookup fails, plans keep a generic line name instead of blocking the list.
    /// </summary>
    private async Task<Dictionary<Guid, string>> LoadLineNamesAsync(CancellationToken ct)
    {
        var response = await http.GetAsync(LinesUrl, ct);
        if (!response.IsSuccessStatusCode)
        {
            return [];
        }

        var lines = await response.Content.ReadFromJsonAsync<List<LineSummaryDto>>(
            cancellationToken: ct) ?? [];

        return lines.ToDictionary(line => line.Id, line => line.Name);
    }

    /// <summary>
    /// Merges an assignment with the detail of its plan, matching the recorded
    /// executions to each task by task id.
    /// </summary>
    private static MyPlanItem BuildPlanItem(
        ExecProgressDto progress,
        PlanViewDto plan,
        IReadOnlyDictionary<Guid, string> lineNames)
    {
        var executionsByTask = progress.executions
            .GroupBy(execution => execution.task.id)
            .ToDictionary(group => group.Key, group => group.ToList());

        var tasks = plan.PlanTasks
            .OrderBy(entry => entry.order)
            .Select(entry => BuildTaskItem(
                entry,
                executionsByTask.GetValueOrDefault(entry.task.id) ?? []))
            .ToList();

        return new MyPlanItem(
            progress.assignation.id,
            progress.assignation.planId,
            lineNames.GetValueOrDefault(plan.Plan.lineId, "Unknown line"),
            progress.assignation.date,
            tasks);
    }

    /// <summary>
    /// Builds a task item and derives its state from the recorded executions.
    /// </summary>
    private static MyPlanTaskItem BuildTaskItem(
        PlanTasksinOrderDto entry,
        List<PlanExecutionsDto> executions)
    {
        var state = executions.Any(execution => execution.compliance)
            ? TaskExecutionState.Completed
            : executions.Count > 0
                ? TaskExecutionState.NotCompleted
                : TaskExecutionState.Pending;

        // Execution ids are time ordered, so this lists the newest execution first.
        var records = executions
            .OrderByDescending(execution => execution.id)
            .Select(execution => new TaskExecutionItem(
                execution.id, execution.date, execution.compliance, execution.comments))
            .ToList();

        return new MyPlanTaskItem(
            entry.task.id,
            entry.task.description,
            entry.task.type,
            entry.task.criticality,
            entry.order,
            state,
            records);
    }
}
