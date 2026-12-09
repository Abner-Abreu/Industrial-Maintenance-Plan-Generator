using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Blazored.LocalStorage;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.TaskBank;

namespace IndustrialPlanGenerator.Web.Client.Services.TaskBankService;

/// <summary>HTTP implementation of <see cref="ITaskBankService"/>.</summary>
/// <param name="http">HTTP client whose base address points to the API.</param>
/// <param name="storage">Local storage that holds the authentication token.</param>
public sealed class TaskBankService(HttpClient http, ILocalStorageService storage) : ITaskBankService
{
    private const string TasksUrl = "api/tareas";
    private const string LinesUrl = "api/lines";
    private const string TokenKey = "authToken";

    // Used to read responses: accepts enums sent either as text or as numbers.
    private static readonly JsonSerializerOptions ReadOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    /// <inheritdoc />
    public async Task<IReadOnlyList<LineSummaryDto>> GetLinesAsync(CancellationToken ct = default) =>
        await SendAsync<List<LineSummaryDto>>(HttpMethod.Get, LinesUrl, ct: ct) ?? [];

    /// <inheritdoc />
    public async Task<IReadOnlyList<EquipmentSystemDto>> GetSystemsAsync(Guid lineId, CancellationToken ct = default) =>
        await SendAsync<List<EquipmentSystemDto>>(HttpMethod.Get, $"{LinesUrl}/{lineId}/systems", ct: ct) ?? [];

    /// <inheritdoc />
    public async Task<IReadOnlyList<TaskDto>> GetTasksAsync(TaskFilterDto filter, CancellationToken ct = default) =>
        await SendAsync<List<TaskDto>>(HttpMethod.Get, BuildFilterUrl(filter), ct: ct) ?? [];

    /// <inheritdoc />
    public async Task<GetTaskResult> GetTaskAsync(Guid id, CancellationToken ct = default)
    {
        try
        {
            var task = await SendAsync<TaskDto>(HttpMethod.Get, $"{TasksUrl}/{id}", ct: ct)
                ?? throw new InvalidOperationException("The API returned an empty task.");

            return new GetTaskResult(GetTaskStatus.Found, task);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return new GetTaskResult(GetTaskStatus.NotFound, null);
        }
    }

    /// <inheritdoc />
    public async Task<CreateTaskResult> CreateTaskAsync(TaskCreateDto request, CancellationToken ct = default)
    {
        // A 409 is an expected outcome and its body holds the existing task.
        using var response = await SendCoreAsync(
            HttpMethod.Post, TasksUrl, JsonContent.Create(request), HttpStatusCode.Conflict, ct);

        var task = await ReadAsync<TaskDto>(response, ct)
            ?? throw new InvalidOperationException("The API returned an empty task.");

        var status = response.StatusCode == HttpStatusCode.Conflict
            ? CreateTaskStatus.Duplicate
            : CreateTaskStatus.Created;

        return new CreateTaskResult(status, task);
    }

    /// <inheritdoc />
    public async Task<ReclassifyTaskStatus> ReclassifyTaskAsync(Guid id, TaskUpdateDto request, CancellationToken ct = default)
    {
        try
        {
            using var response = await SendCoreAsync(
                HttpMethod.Put, $"{TasksUrl}/{id}", JsonContent.Create(request), ct: ct);

            return ReclassifyTaskStatus.Reclassified;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return ReclassifyTaskStatus.NotFound;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return ReclassifyTaskStatus.InValidPlan;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TaskDto>> GetDuplicateTasksAsync(CancellationToken ct = default) =>
        await SendAsync<List<TaskDto>>(HttpMethod.Get, $"{TasksUrl}/duplicados", ct: ct) ?? [];

    /// <inheritdoc />
    public async Task<MarkDuplicateStatus> MarkAsDuplicateAsync(Guid id, CancellationToken ct = default)
    {
        try
        {
            using var response = await SendCoreAsync(
                HttpMethod.Put, $"{TasksUrl}/{id}/marcar-duplicada", ct: ct);

            return MarkDuplicateStatus.Marked;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return MarkDuplicateStatus.NotFound;
        }
    }

    // The only place that knows how TAR-1 receives the filter (query string).
    private static string BuildFilterUrl(TaskFilterDto filter)
    {
        var parameters = new List<string>();

        if (filter.LineId is { } lineId) parameters.Add($"lineId={lineId}");
        if (filter.SystemId is { } systemId) parameters.Add($"systemId={systemId}");
        if (filter.Type is { } type) parameters.Add($"type={type}");
        if (filter.Criticality is { } criticality) parameters.Add($"criticality={criticality}");

        return parameters.Count == 0 ? TasksUrl : $"{TasksUrl}?{string.Join('&', parameters)}";
    }

    private async Task<T?> SendAsync<T>(
        HttpMethod method, string url, HttpContent? content = null, CancellationToken ct = default)
    {
        using var response = await SendCoreAsync(method, url, content, ct: ct);
        return await ReadAsync<T>(response, ct);
    }

    // The caller owns the returned response. allowedStatus is returned instead of throwing.
    private async Task<HttpResponseMessage> SendCoreAsync(
        HttpMethod method,
        string url,
        HttpContent? content = null,
        HttpStatusCode? allowedStatus = null,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Content = content;

        var token = await storage.GetItemAsync<string>(TokenKey, ct);
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var response = await http.SendAsync(request, ct);
        if (response.StatusCode == allowedStatus)
        {
            return response;
        }

        try
        {
            response.EnsureSuccessStatusCode();
            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    // Returns default when the body is empty.
    private static async Task<T?> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        var body = await response.Content.ReadAsByteArrayAsync(ct);
        return body.Length == 0 ? default : JsonSerializer.Deserialize<T>(body, ReadOptions);
    }
}