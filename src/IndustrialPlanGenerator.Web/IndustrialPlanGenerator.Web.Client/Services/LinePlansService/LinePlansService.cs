using System.Text.Json;
using System.Text.Json.Serialization;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.PlanAssig;
using IndustrialPlanGenerator.Services.Contracts.PlanExec;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.Reinspection;
using IndustrialPlanGenerator.Services.Contracts.Validations;
using IndustrialPlanGenerator.Web.Client.Models;
using IndustrialPlanGenerator.Web.Client.Services.LinePlansService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.LinePlansService;

/// <summary>
/// HTTP implementation of <see cref="ILinePlansService"/> (issue #44).
/// Reads the plans of a production line, the detail of a plan and its complete
/// traceability history. Display names (line, creator, operator, system, support
/// technician and reviewer) are resolved here so the page depends only on this service.
/// </summary>
public sealed partial class LinePlansService(HttpClient http) : ILinePlansService
{
    // Reads enums whether the API sends them as text or as numbers.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    /// <inheritdoc />
    public async Task<ServiceResult<LinePlansView>> GetLinePlansAsync(
        Guid? lineId = null, CancellationToken ct = default)
    {
        try
        {
            var (lines, linesError) = await FetchAsync<List<LineSummaryDto>>("/api/lines", ct);
            if (linesError is not null)
            {
                return ServiceResult<LinePlansView>.Failure(linesError);
            }

            lines ??= [];

            var selectedLineId = lineId ?? lines.FirstOrDefault()?.Id;
            if (selectedLineId is null)
            {
                return ServiceResult<LinePlansView>.Success(
                    new LinePlansView(lines, null, []));
            }

            // PLN-3: the line filter is always sent because a technician without a
            // line filter receives an empty list from the API.
            var (plans, plansError) = await FetchAsync<List<PlanDto>>(
                $"/api/planes?lineId={selectedLineId}", ct);
            if (plansError is not null)
            {
                return ServiceResult<LinePlansView>.Failure(plansError);
            }

            plans ??= [];

            // The listing already includes the creator name when the API resolves it;
            // missing ones are looked up through USR-2 with a per-call cache.
            var missingCreatorIds = plans
                .Where(plan => string.IsNullOrWhiteSpace(plan.CreatorName))
                .Select(plan => plan.techId);
            var userNames = await FetchUserNamesAsync(missingCreatorIds, ct);

            var items = plans
                .Select(plan => new PlanListItem(
                    plan.id,
                    plan.lineId,
                    plan.techId,
                    ResolveCreatorName(plan.techId, plan.CreatorName, userNames),
                    plan.creationDate,
                    plan.Status,
                    plan.AllCriteriaMet,
                    plan.PlanParameters))
                .ToList();

            return ServiceResult<LinePlansView>.Success(
                new LinePlansView(lines, selectedLineId, items));
        }
        catch (Exception ex)
        {
            return ServiceResult<LinePlansView>.Failure(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PlanDetailView>> GetPlanDetailAsync(
        Guid planId, CancellationToken ct = default)
    {
        try
        {
            var (planView, planError) = await FetchAsync<PlanViewDto>($"/api/planes/{planId}", ct);
            if (planError is not null)
            {
                return ServiceResult<PlanDetailView>.Failure(planError);
            }

            if (planView is null)
            {
                return ServiceResult<PlanDetailView>.Failure("The plan could not be read.");
            }

            var plan = planView.Plan;

            // Lookups are display-only: failures fall back to the shortened ids.
            // The creator is only looked up when the API did not provide the name.
            var lineDetail = await FetchLineDetailAsync(plan.lineId, ct);
            var userNames = string.IsNullOrWhiteSpace(plan.CreatorName)
                ? await FetchUserNamesAsync([plan.techId], ct)
                : new Dictionary<Guid, string>();
            var systemNames = GetSystemNames(lineDetail);

            var tasks = planView.PlanTasks
                .OrderBy(item => item.order)
                .Select(item => new PlanTaskItem(
                    item.order,
                    item.task.id,
                    item.task.description,
                    item.task.type,
                    item.task.criticality,
                    item.task.systemId,
                    ResolveSystemName(item.task.systemId, systemNames)))
                .ToList();

            // ViewPlan does not fill the optional PlanDto fields yet, so the
            // parameters come from the detail and the creator from USR-2.
            var parameters = planView.Parameters ?? plan.PlanParameters;

            return ServiceResult<PlanDetailView>.Success(new PlanDetailView(
                plan.id,
                plan.lineId,
                ResolveLineName(plan.lineId, lineDetail),
                plan.techId,
                ResolveCreatorName(plan.techId, plan.CreatorName, userNames),
                plan.creationDate,
                plan.Status,
                plan.AllCriteriaMet,
                parameters,
                tasks));
        }
        catch (Exception ex)
        {
            return ServiceResult<PlanDetailView>.Failure(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PlanTraceabilityView>> GetPlanTraceabilityAsync(
        Guid planId, CancellationToken ct = default)
    {
        try
        {
            var (planView, planError) = await FetchAsync<PlanViewDto>($"/api/planes/{planId}", ct);
            if (planError is not null)
            {
                return ServiceResult<PlanTraceabilityView>.Failure(planError);
            }

            if (planView is null)
            {
                return ServiceResult<PlanTraceabilityView>.Failure("The plan could not be read.");
            }

            var plan = planView.Plan;

            // ASG-3: assignments of the plan (cancelled assignments are excluded by the API).
            var (assignments, assignmentsError) = await FetchAsync<List<AssignationDto>>(
                $"/api/asignaciones?planId={planId}", ct);
            if (assignmentsError is not null)
            {
                return ServiceResult<PlanTraceabilityView>.Failure(assignmentsError);
            }

            assignments ??= [];

            // REI-2: reinspections of the plan's line; filtered by execution below.
            var (reinspections, reinspectionsError) = await FetchAsync<List<ReinspectionDto>>(
                $"/api/reinspecciones?lineId={plan.lineId}", ct);
            if (reinspectionsError is not null)
            {
                return ServiceResult<PlanTraceabilityView>.Failure(reinspectionsError);
            }

            reinspections ??= [];

            // VAL-2 returns the validations visible to the user; filtered by plan below.
            var (validations, validationsError) = await FetchAsync<List<ValidationDto>>(
                "/api/validaciones", ct);
            if (validationsError is not null)
            {
                return ServiceResult<PlanTraceabilityView>.Failure(validationsError);
            }

            validations ??= [];

            // EJE-2 returns the executions of one assignment at a time.
            var executionsByAssignment = new Dictionary<Guid, List<PlanExecutionsDto>>();
            foreach (var assignment in assignments)
            {
                var (executions, executionsError) = await FetchAsync<List<PlanExecutionsDto>>(
                    $"/api/asignaciones/{assignment.id}", ct);
                if (executionsError is not null)
                {
                    return ServiceResult<PlanTraceabilityView>.Failure(executionsError);
                }

                executionsByAssignment[assignment.id] = executions ?? [];
            }

            var lineDetail = await FetchLineDetailAsync(plan.lineId, ct);
            var systemNames = GetSystemNames(lineDetail);
            var tasks = planView.PlanTasks
                .OrderBy(item => item.order)
                .Select(item => new PlanTaskItem(
                    item.order,
                    item.task.id,
                    item.task.description,
                    item.task.type,
                    item.task.criticality,
                    item.task.systemId,
                    ResolveSystemName(item.task.systemId, systemNames)))
                .ToList();

            // REI-2 is filtered by line, so keep only reinspections of this plan's executions.
            var executionIds = executionsByAssignment.Values
                .SelectMany(executions => executions)
                .Select(execution => execution.id)
                .ToHashSet();
            var planReinspections = reinspections
                .Where(reinspection => executionIds.Contains(reinspection.exec.executionId))
                .ToList();

            // VAL-2 has no plan filter; keep this plan's validations and show the latest one.
            var planValidations = validations
                .Where(validation => validation.planId == planId)
                .ToList();
            var latestValidation = planValidations
                .OrderByDescending(validation => validation.validationDate)
                .ThenByDescending(validation => validation.id)
                .FirstOrDefault();

            // Resolve every user appearing in the chain once per call.
            var userIds = new List<Guid> { plan.techId };
            userIds.AddRange(assignments.Select(assignment => assignment.operatorId));
            userIds.AddRange(planReinspections
                .Where(reinspection => reinspection.techId.HasValue)
                .Select(reinspection => reinspection.techId!.Value));
            if (latestValidation is not null)
            {
                userIds.Add(latestValidation.planManagerId);
            }

            var userNames = await FetchUserNamesAsync(userIds, ct);

            var planStage = new PlanTraceabilityPlan(
                plan.id,
                plan.creationDate,
                ResolveCreatorName(plan.techId, plan.CreatorName, userNames),
                plan.Status);

            PlanTraceabilityValidation? validationStage = latestValidation is null
                ? null
                : new PlanTraceabilityValidation(
                    latestValidation.id,
                    latestValidation.validationDate,
                    latestValidation.result,
                    latestValidation.planManagerId,
                    ResolveUserName(latestValidation.planManagerId, userNames),
                    latestValidation.comments);

            var rows = BuildRows(
                tasks,
                planStage,
                assignments,
                executionsByAssignment,
                planReinspections,
                validationStage,
                userNames);

            return ServiceResult<PlanTraceabilityView>.Success(new PlanTraceabilityView(
                plan.id,
                plan.lineId,
                ResolveLineName(plan.lineId, lineDetail),
                rows));
        }
        catch (Exception ex)
        {
            return ServiceResult<PlanTraceabilityView>.Failure(ex.Message);
        }
    }

    /// <summary>
    /// Flattens the plan chain into rows ordered by task, assignment, execution and
    /// reinspection. Stages without a record are left null so pending steps remain visible.
    /// </summary>
    private static List<PlanTraceabilityRow> BuildRows(
        IReadOnlyList<PlanTaskItem> tasks,
        PlanTraceabilityPlan plan,
        IReadOnlyList<AssignationDto> assignments,
        IReadOnlyDictionary<Guid, List<PlanExecutionsDto>> executionsByAssignment,
        IReadOnlyList<ReinspectionDto> reinspections,
        PlanTraceabilityValidation? validation,
        IReadOnlyDictionary<Guid, string> userNames)
    {
        var rows = new List<PlanTraceabilityRow>();

        foreach (var task in tasks)
        {
            // A plan without assignments still traces each task.
            if (assignments.Count == 0)
            {
                rows.Add(new PlanTraceabilityRow(task, plan, null, null, null, validation));
                continue;
            }

            foreach (var assignment in assignments)
            {
                var assignmentStage = new PlanTraceabilityAssignment(
                    assignment.id,
                    assignment.operatorId,
                    ResolveUserName(assignment.operatorId, userNames),
                    assignment.date);

                // Each assignment covers every task of the plan; tasks without an
                // execution stay in the chain with the execution and reinspection empty.
                var taskExecutions = executionsByAssignment[assignment.id]
                    .Where(execution => execution.task.id == task.TaskId)
                    .ToList();

                if (taskExecutions.Count == 0)
                {
                    rows.Add(new PlanTraceabilityRow(
                        task, plan, assignmentStage, null, null, validation));
                    continue;
                }

                foreach (var execution in taskExecutions)
                {
                    var executionStage = new PlanTraceabilityExecution(
                        execution.id,
                        execution.date,
                        execution.compliance,
                        execution.comments);

                    var executionReinspections = reinspections
                        .Where(reinspection => reinspection.exec.executionId == execution.id)
                        .ToList();

                    if (executionReinspections.Count == 0)
                    {
                        rows.Add(new PlanTraceabilityRow(
                            task, plan, assignmentStage, executionStage, null, validation));
                        continue;
                    }

                    foreach (var reinspection in executionReinspections)
                    {
                        var reinspectionStage = new PlanTraceabilityReinspection(
                            reinspection.id,
                            reinspection.date,
                            reinspection.status,
                            reinspection.techId,
                            reinspection.techId is { } supportTechId
                                ? ResolveUserName(supportTechId, userNames)
                                : null,
                            reinspection.manualResult,
                            reinspection.resultDate);

                        rows.Add(new PlanTraceabilityRow(
                            task, plan, assignmentStage, executionStage, reinspectionStage, validation));
                    }
                }
            }
        }

        return rows;
    }

    /// <summary>
    /// Sends a GET request and reads the JSON body. Non-success responses are
    /// translated to the message returned by <see cref="ApiError"/>.
    /// </summary>
    private async Task<(T? Data, string? Error)> FetchAsync<T>(string url, CancellationToken ct)
    {
        using var response = await http.GetAsync(url, ct);

        if (!response.IsSuccessStatusCode)
        {
            var failure = await ApiError.HandleAsync<T>(response);
            return (default, failure.ErrorMessage ?? "The request failed.");
        }

        var json = await response.Content.ReadAsStringAsync(ct);

        // An empty body is read as null so callers can decide what it means.
        if (string.IsNullOrWhiteSpace(json))
        {
            return (default, null);
        }

        var data = JsonSerializer.Deserialize<T>(json, JsonOptions);
        return (data, null);
    }
}
