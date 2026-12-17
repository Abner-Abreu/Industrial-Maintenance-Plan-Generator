using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Blazored.LocalStorage;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Catalogs;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Reports;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Services.ReportsService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.ReportsService;

/// <summary>
/// HTTP implementation of <see cref="IReportsService"/>: calls the report endpoints (REP-*)
/// and completes their data with the lines, systems, users and shifts endpoints.
/// </summary>
public sealed class ReportsService(HttpClient http, ILocalStorageService storage) : IReportsService
{
    private const string ReportsUrl = "api/reportes";
    private const string UnknownUser = "Usuario no disponible";

    // Same key used by AuthService and JwtAuthStateProvider.
    private const string TokenKey = "authToken";

    // Accepts enums sent either as numbers or as text.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly Dictionary<Guid, string> _userNames = [];

    /// <inheritdoc />
    public async Task<IReadOnlyList<LineSummaryDto>> LoadLinesAsync(CancellationToken ct = default)
        => await GetListAsync<LineSummaryDto>("api/lines", ct);

    /// <inheritdoc />
    public async Task<IReadOnlyList<PlanReportModel>> LoadLinePlansAsync(
        Guid lineId, CancellationToken ct = default)
    {
        var rows = await GetPlanRowsAsync(lineId, ct);
        var result = new List<PlanReportModel>();

        foreach (var row in rows)
        {
            result.Add(new PlanReportModel(
                row.Plan.planId,
                row.Plan.creationDate,
                await GetUserNameAsync(row.Plan.creatorId, ct),
                row.Parameter.preventiveProportion,
                row.Parameter.correctiveProportion,
                row.Parameter.predictiveProportion));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ExecutedTaskModel>> LoadMostExecutedTasksAsync(
        Guid lineId, int top = 10, CancellationToken ct = default)
    {
        // REP-2 returns one row per execution of the top tasks.
        var rows = await GetReportAsync<ReportTasksDto>(
            $"tareas-mas-ejecutadas?lineaId={lineId}&top={top}", ct);

        var systems = (await GetListAsync<EquipmentSystemDto>($"api/lines/{lineId}/systems", ct))
            .ToDictionary(s => s.Id, s => s.Name);

        return rows
            .GroupBy(t => t.id)
            .OrderByDescending(g => g.Count())
            .Select(g =>
            {
                var task = g.First();
                return new ExecutedTaskModel(
                    task.id,
                    task.description,
                    task.criticality,
                    systems.GetValueOrDefault(task.systemId, "Sistema no disponible"),
                    g.Count());
            })
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<OperatorPerformanceModel>> LoadOperatorPerformanceAsync(
        Guid lineId, Guid planId, CancellationToken ct = default)
    {
        var rows = await GetPerformanceRowsAsync(planId, ct);
        var names = await GetOperatorNamesAsync(lineId, ct);
        var result = new List<OperatorPerformanceModel>();

        // An operator can appear once per assignment, so the rows are merged.
        foreach (var group in rows.GroupBy(r => r.operatorId))
        {
            var executions = group.SelectMany(r => r.performance).ToList();
            var name = names.GetValueOrDefault(group.Key) ?? await GetUserNameAsync(group.Key, ct);

            result.Add(new OperatorPerformanceModel(
                group.Key,
                name,
                Compliance(executions.Select(e => e.compliance)),
                Enum.GetValues<Criticality>()
                    .Select(c => new CriticalityComplianceModel(
                        c, Compliance(executions.Where(e => e.criticality == c).Select(e => e.compliance))))
                    .ToList()));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LinePlanComparisonModel>> LoadPlanComparisonAsync(
        IReadOnlyList<Guid> lineIds, CancellationToken ct = default)
    {
        if (lineIds.Count == 0) return [];

        var rows = await GetReportAsync<ReportComparativaPlanDto>(
            $"comparativa-planes?lineaIds={string.Join(',', lineIds.Distinct())}", ct);
        var lineNames = await GetLineNamesAsync(ct);
        var result = new List<LinePlanComparisonModel>();

        foreach (var row in rows)
        {
            var planRows = await GetPlanRowsAsync(row.lineId, ct);
            // REP-5 has no plan ID: match by position only when no plan is missing from REP-1.
            var canMatch = planRows.Count == row.comparativeValues.Count;
            var usedLabels = new Dictionary<string, int>();
            var plans = new List<PlanComparisonModel>();

            for (var i = 0; i < row.comparativeValues.Count; i++)
            {
                var comparison = row.comparativeValues[i];
                var plan = canMatch ? planRows[i].Plan : null;

                plans.Add(new PlanComparisonModel(
                    BuildLabel(comparison.distribution, usedLabels),
                    plan?.planId,
                    plan?.creationDate,
                    plan is null ? null : await GetUserNameAsync(plan.creatorId, ct),
                    comparison.criteriaMet,
                    comparison.distribution
                        .GroupBy(d => (d.systemId, d.systemName, d.criticality))
                        .Select(g => new DistributionModel(g.Key.systemName, g.Key.criticality, g.Count()))
                        .ToList()));
            }

            result.Add(new LinePlanComparisonModel(
                row.lineId, lineNames.GetValueOrDefault(row.lineId, "Línea no disponible"), plans));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LineCorrelationModel>> LoadCriticalityCorrelationAsync(
        IReadOnlyList<Guid> lineIds, CancellationToken ct = default)
    {
        var lineNames = await GetLineNamesAsync(ct);
        var result = new List<LineCorrelationModel>();

        foreach (var lineId in lineIds.Distinct())
        {
            var rows = await GetCorrelationRowsAsync(lineId, ct);
            var levels = Enum.GetValues<Criticality>()
                .Select(c => new CriticalityComplianceModel(
                    c,
                    Compliance(rows.Where(r => r.criticality == c)
                        .SelectMany(r => r.Performance)
                        .Select(p => p.compliance))))
                .ToList();

            result.Add(new LineCorrelationModel(
                lineId, lineNames.GetValueOrDefault(lineId, "Línea no disponible"), levels));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<NonComplianceTaskModel>> LoadTopNonComplianceTasksAsync(
        IReadOnlyList<Guid> lineIds, int top = 10, CancellationToken ct = default)
    {
        var lineNames = await GetLineNamesAsync(ct);
        var executions = new List<(Guid LineId, ReportAveragePerformanceDto Execution)>();
        var technicians = new Dictionary<Guid, Guid>(); // task ID -> technician ID

        foreach (var lineId in lineIds.Distinct())
        {
            var rows = await GetCorrelationRowsAsync(lineId, ct);
            executions.AddRange(rows.SelectMany(r => r.Performance).Select(p => (lineId, p)));

            foreach (var row in await GetReportAsync<ReportNonComplianceTasksDto>(
                         $"tareas-incumplidas?lineaId={lineId}", ct))
            {
                technicians[row.task.id] = row.techId;
            }
        }

        var ranking = executions
            .GroupBy(e => e.Execution.task.id)
            .Select(g => (
                g.First().LineId,
                Task: g.First().Execution.task,
                Compliance: Compliance(g.Select(e => e.Execution.compliance))))
            .Where(x => x.Compliance.Fulfilled < x.Compliance.Executions)
            .OrderBy(x => x.Compliance.Rate)
            .ThenByDescending(x => x.Compliance.Executions)
            .Take(top);

        var result = new List<NonComplianceTaskModel>();

        foreach (var item in ranking)
        {
            var technician = technicians.TryGetValue(item.Task.id, out var techId)
                ? await GetUserNameAsync(techId, ct)
                : null;

            result.Add(new NonComplianceTaskModel(
                item.Task.id,
                item.Task.description,
                lineNames.GetValueOrDefault(item.LineId, "Línea no disponible"),
                technician,
                item.Compliance));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ShiftReinspectionModel>> LoadReinspectionComparisonAsync(
        Guid lineId, CancellationToken ct = default)
    {
        var shiftRows = await GetReportAsync<ReportReinspection>(
            $"reinspeccion-vs-turno?lineaId={lineId}", ct);
        if (shiftRows.Count == 0) return [];

        var plans = await GetPlanRowsAsync(lineId, ct);
        var performance = (await Task.WhenAll(plans.Select(p => GetPerformanceRowsAsync(p.Plan.planId, ct))))
            .SelectMany(rows => rows)
            .SelectMany(r => r.performance.Select(e => (r.operatorId, e.compliance)))
            .ToList();

        var shiftNames = (await GetListAsync<ShiftDto>("api/catalogs/shifts", ct))
            .ToDictionary(s => s.Id, s => s.Name);
        var operatorNames = await GetOperatorNamesAsync(lineId, ct);
        var result = new List<ShiftReinspectionModel>();

        foreach (var row in shiftRows)
        {
            var requesterIds = row.comparative.reinspectionOperators;
            var shiftIds = requesterIds.Concat(row.comparative.otherOperators).ToHashSet();
            var requesters = new List<OperatorComplianceModel>();

            foreach (var id in requesterIds)
            {
                var name = operatorNames.GetValueOrDefault(id) ?? await GetUserNameAsync(id, ct);
                requesters.Add(new OperatorComplianceModel(
                    id, name, Compliance(performance.Where(p => p.operatorId == id).Select(p => p.compliance))));
            }

            result.Add(new ShiftReinspectionModel(
                row.shiftId,
                shiftNames.GetValueOrDefault(row.shiftId, "Turno no disponible"),
                row.comparative.percentage,
                Compliance(performance.Where(p => shiftIds.Contains(p.operatorId)).Select(p => p.compliance)),
                requesters));
        }

        return result;
    }

    private Task<List<ReportPlanParametersDto>> GetPlanRowsAsync(Guid lineId, CancellationToken ct)
        => GetReportAsync<ReportPlanParametersDto>($"planes-generados?lineaId={lineId}", ct);

    private Task<List<ReportOperatorPerformanceDto>> GetPerformanceRowsAsync(Guid planId, CancellationToken ct)
        => GetReportAsync<ReportOperatorPerformanceDto>($"desempeno-operarios?planId={planId}", ct);

    private Task<List<ReportLineAvgPerfDto>> GetCorrelationRowsAsync(Guid lineId, CancellationToken ct)
        => GetReportAsync<ReportLineAvgPerfDto>($"correlacion-criticidad?lineaId={lineId}", ct);

    private async Task<Dictionary<Guid, string>> GetLineNamesAsync(CancellationToken ct)
        => (await GetListAsync<LineSummaryDto>("api/lines", ct)).ToDictionary(l => l.Id, l => l.Name);

    private async Task<Dictionary<Guid, string>> GetOperatorNamesAsync(Guid lineId, CancellationToken ct)
        => (await GetListAsync<LineOperatorDto>($"api/lines/{lineId}/operators", ct))
            .ToDictionary(o => o.Id, o => o.Name);

    private async Task<string> GetUserNameAsync(Guid id, CancellationToken ct)
    {
        if (_userNames.TryGetValue(id, out var cached)) return cached;

        string name;
        try
        {
            name = (await GetAsync<UserDetailDto>($"api/users/{id}", ct))?.Name ?? UnknownUser;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            name = UnknownUser; // Deleted users are no longer returned.
        }

        _userNames[id] = name;
        return name;
    }

    /// <summary>Calls a report endpoint, where 401 means no access to the line.</summary>
    private async Task<List<T>> GetReportAsync<T>(string path, CancellationToken ct)
    {
        try
        {
            return await GetListAsync<T>($"{ReportsUrl}/{path}", ct);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException("No access to this report.", ex);
        }
    }

    private async Task<List<T>> GetListAsync<T>(string url, CancellationToken ct)
        => await GetAsync<List<T>>(url, ct) ?? [];

    /// <summary>Sends a GET with the JWT attached to this request only.</summary>
    private async Task<T?> GetAsync<T>(string url, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);

        var token = await storage.GetItemAsStringAsync(TokenKey, ct);
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode(); // Throws HttpRequestException with StatusCode set.

        // An empty body is treated as no data; ReadFromJsonAsync would throw on it.
        var body = await response.Content.ReadAsStringAsync(ct);
        return string.IsNullOrWhiteSpace(body) ? default : JsonSerializer.Deserialize<T>(body, Json);
    }

    private static ComplianceModel Compliance(IEnumerable<bool> results)
    {
        var list = results.ToList();
        return new ComplianceModel(list.Count, list.Count(completed => completed));
    }

    private static string BuildLabel(List<ReportDistribDto> distribution, Dictionary<string, int> used)
    {
        var systems = distribution
            .GroupBy(d => (d.systemId, d.systemName))
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key.systemName)
            .Select(g => g.Key.systemName)
            .ToList();

        var label = systems.Count == 0 ? "Plan sin tareas" : string.Join(", ", systems.Take(2));
        if (systems.Count > 2) label += $" (+{systems.Count - 2})";

        used[label] = used.GetValueOrDefault(label) + 1;
        return used[label] > 1 ? $"{label} #{used[label]}" : label;
    }
}