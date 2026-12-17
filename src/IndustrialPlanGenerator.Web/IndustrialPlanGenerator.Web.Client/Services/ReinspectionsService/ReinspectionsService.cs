using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Blazored.LocalStorage;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.PlanExec;
using IndustrialPlanGenerator.Services.Contracts.Reinspection;
using IndustrialPlanGenerator.Services.Contracts.TaskBank;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Services.ReInspectionsService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.ReInspectionsService;

/// <summary>
/// HTTP implementation of <see cref="IReInspectionsService"/> (REI-1 to REI-4).
/// Every endpoint requires an authenticated user, so the JWT is attached to every request.
/// </summary>
public sealed class ReInspectionsService(HttpClient http, ILocalStorageService storage) : IReInspectionsService
{
    private const string ReinspectionsUrl = "api/reinspecciones";
    private const string LinesUrl = "api/lines";
    private const string UsersUrl = "api/users";
    private const string TasksUrl = "api/tareas";
    private const string MyAssignationsUrl = "api/mis-asignaciones";

    // Maximum page size accepted by USR-1.
    private const int UsersPageSize = 100;

    // Same key used by AuthService and JwtAuthStateProvider.
    private const string TokenKey = "authToken";

    // Reads enums whether the API sends them as text or as numbers.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReinspectionItem>> LoadReinspectionsAsync(
        ReinspectionFilterDto? filter = null, CancellationToken ct = default)
    {
        var url = WithQuery(
            ReinspectionsUrl,
            ("Status", filter?.Status?.ToString()),
            ("LineId", filter?.LineId?.ToString()),
            ("OperatorId", filter?.OperatorId?.ToString()),
            ("TechId", filter?.TechId?.ToString()));

        var reinspections = await GetAsync<List<ReinspectionDto>>(url, ct) ?? [];

        return await ToItemsAsync(reinspections, ct);
    }

    /// <inheritdoc />
    public async Task<ReinspectionItem> LoadReinspectionAsync(
        Guid reinspectionId, CancellationToken ct = default)
    {
        var reinspection = await GetAsync<ReinspectionDto>($"{ReinspectionsUrl}/{reinspectionId}", ct)
                           ?? throw new InvalidOperationException(
                               $"Reinspection {reinspectionId} returned an empty response.");

        return (await ToItemsAsync([reinspection], ct))[0];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LineSummaryDto>> LoadLinesAsync(CancellationToken ct = default)
    {
        return await GetAsync<List<LineSummaryDto>>(LinesUrl, ct) ?? [];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ExecutionOption>> LoadReinspectableExecutionsAsync(
        Guid lineId, CancellationToken ct = default)
    {
        var assignations = await LoadMyAssignationsAsync(lineId, ct);

        // Only the latest execution of each task can be reinspected, and only when it is non-compliant.
        return assignations
            .SelectMany(a => a.executions
                .GroupBy(e => e.task.id)
                .Select(group => group.OrderByDescending(e => e.id).First())
                .Where(e => !e.compliance)
                .Select(e => new ExecutionOption(
                    e.id,
                    e.task.id,
                    e.task.description,
                    e.task.criticality,
                    a.assignation.planId,
                    a.assignation.date,
                    e.comments)))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LineTechnicianDto>> LoadLineTechniciansAsync(
        Guid lineId, CancellationToken ct = default)
    {
        return await GetAsync<List<LineTechnicianDto>>($"{LinesUrl}/{lineId}/technicians", ct) ?? [];
    }
    
    /// <inheritdoc />
    public async Task<ReinspectionItem> CreateReinspectionAsync(
        ReinspectionCreateDto request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        using var response = await SendCoreAsync(HttpMethod.Post, ReinspectionsUrl, request, ct);
        var json = await response.Content.ReadAsStringAsync(ct);

        // The API does not return 422 yet: a rejected request arrives as 201 without a reinspection.
        var created = string.IsNullOrWhiteSpace(json)
            ? null
            : JsonSerializer.Deserialize<ReinspectionDto>(json, JsonOptions);

        if (created is null || created.id == Guid.Empty)
        {
            throw new HttpRequestException(
                "The reinspection request was rejected.", null, HttpStatusCode.UnprocessableEntity);
        }

        return (await ToItemsAsync([created], ct))[0];
    }

    /// <inheritdoc />
    public async Task UpdateStatusAsync(
        Guid reinspectionId, ReinspectionStatus status, CancellationToken ct = default)
    {
        // The API takes the target status in the query; it only allows one step forward
        // and answers 200 without a body (422 when the change is not allowed).
        await SendCoreAsync(
            HttpMethod.Put, $"{ReinspectionsUrl}/{reinspectionId}/estado?status={status}", body: null, ct);
    }

    /// <inheritdoc />
    public async Task RecordResultAsync(
        Guid reinspectionId, ReinspectionResultDto result, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(result);

        // The API answers 200 without a body.
        using var response = await SendCoreAsync(
            HttpMethod.Post, $"{ReinspectionsUrl}/{reinspectionId}/resultado", result, ct);
    }

    private async Task<IReadOnlyList<ExecProgressDto>> LoadMyAssignationsAsync(
        Guid lineId, CancellationToken ct)
    {
        return await GetAsync<List<ExecProgressDto>>($"{MyAssignationsUrl}?lineaId={lineId}", ct) ?? [];
    }

    /// <summary>
    /// Resolves the texts of the reinspections. These lookups are best effort: when one fails,
    /// the corresponding texts are left null and the reinspections are still returned.
    /// </summary>
    private async Task<IReadOnlyList<ReinspectionItem>> ToItemsAsync(
        IReadOnlyList<ReinspectionDto> reinspections, CancellationToken ct)
    {
        if (reinspections.Count == 0)
        {
            return [];
        }

        var (isOperator, executions) = await LoadExecutionTextsAsync(ct);
        var taskDescriptions = new Dictionary<Guid, string?>();
        var technicianNames = new Dictionary<Guid, string?>();
        var items = new List<ReinspectionItem>(reinspections.Count);

        foreach (var reinspection in reinspections)
        {
            var execution = executions.GetValueOrDefault(reinspection.exec.executionId);
            var description = execution?.TaskDescription;

            // Operators cannot query the task bank; other roles have no access to the assignations.
            if (!isOperator)
            {
                var taskId = reinspection.exec.taskId;
                if (!taskDescriptions.TryGetValue(taskId, out description))
                {
                    description = (await TryGetAsync<TaskDto>($"{TasksUrl}/{taskId}", ct))?.description;
                    taskDescriptions[taskId] = description;
                }
            }

            string? technicianName = null;
            if (reinspection.techId is { } techId && !technicianNames.TryGetValue(techId, out technicianName))
            {
                technicianName = (await TryGetAsync<UserDetailDto>($"{UsersUrl}/{techId}", ct))?.Name;
                technicianNames[techId] = technicianName;
            }

            items.Add(new ReinspectionItem(
                reinspection.id,
                reinspection.exec.executionId,
                reinspection.exec.taskId,
                description,
                execution?.LineId,
                execution?.LineName,
                reinspection.exec.comments,
                reinspection.techId,
                technicianName,
                reinspection.date,
                reinspection.status,
                reinspection.manualResult));
        }

        return items;
    }

    /// <summary>
    /// Maps the executions of the current operator to their task and line.
    /// A 403 on the assignations means that the user is not an operator.
    /// </summary>
    private async Task<(bool IsOperator, Dictionary<Guid, ExecutionText> Executions)> LoadExecutionTextsAsync(
        CancellationToken ct)
    {
        var texts = new Dictionary<Guid, ExecutionText>();
        var isOperator = false;

        foreach (var line in await TryGetAsync<List<LineSummaryDto>>(LinesUrl, ct) ?? [])
        {
            try
            {
                foreach (var execution in (await LoadMyAssignationsAsync(line.Id, ct)).SelectMany(a => a.executions))
                {
                    texts[execution.id] = new ExecutionText(execution.task.description, line.Id, line.Name);
                }

                isOperator = true;
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                break;
            }
            catch (HttpRequestException)
            {
                // The texts of this line stay unresolved.
            }
        }

        return (isOperator, texts);
    }

    private static string WithQuery(string url, params (string Name, string? Value)[] parameters)
    {
        var query = string.Join('&', parameters
            .Where(p => p.Value is not null)
            .Select(p => $"{p.Name}={Uri.EscapeDataString(p.Value!)}"));

        return query.Length == 0 ? url : $"{url}?{query}";
    }

    /// <summary>
    /// Sends a GET request and deserializes the JSON response body.
    /// </summary>
    private async Task<T?> GetAsync<T>(string url, CancellationToken ct)
    {
        using var response = await SendCoreAsync(HttpMethod.Get, url, body: null, ct);
        var json = await response.Content.ReadAsStringAsync(ct);

        // An empty body is read as null instead of failing, so callers can decide what it means.
        return string.IsNullOrWhiteSpace(json) ? default : JsonSerializer.Deserialize<T>(json, JsonOptions);
    }

    /// <summary>
    /// Like <see cref="GetAsync{T}"/>, but returns null when the request fails.
    /// </summary>
    private async Task<T?> TryGetAsync<T>(string url, CancellationToken ct) where T : class
    {
        try
        {
            return await GetAsync<T>(url, ct);
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    /// <summary>
    /// Builds and sends a request with the JWT attached to this request only.
    /// The bearer header is not set on the shared HttpClient so it never leaks into other services (e.g. login).
    /// The caller owns (and must dispose) the returned response.
    /// </summary>
    private async Task<HttpResponseMessage> SendCoreAsync(
        HttpMethod method, string url, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, url);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        var token = await storage.GetItemAsStringAsync(TokenKey, ct);
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var response = await http.SendAsync(request, ct);

        try
        {
            response.EnsureSuccessStatusCode(); // Throws HttpRequestException with StatusCode set.
            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    private sealed record ExecutionText(string TaskDescription, Guid LineId, string LineName);

    // Only the part of PagedResult<T> that is needed here.
    private sealed record UsersPage(List<UserSummaryDto>? Items);
}