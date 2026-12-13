using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Blazored.LocalStorage;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Services.Contracts.Common;
using IndustrialPlanGenerator.Services.Contracts.PlanAssig;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Services.PlanAssignationsService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.PlanAssignationsService;

/// <summary>
/// Service for the assignations page (administrators).
/// The API only returns ids, so this service resolves operator names, plan data and creator names
/// with one request per distinct id and returns items ready to be shown.
/// Uses the shared contract DTOs directly.
/// </summary>
public sealed class AssignationsService(HttpClient http, ILocalStorageService storage) : IAssignationsService
{
    private const string BaseUrl = "api/asignaciones";
    private const string PlansUrl = "api/planes";
    private const string UsersUrl = "api/users";

    // Maximum page size accepted by the users listing.
    private const int UsersPageSize = 100;

    // Same key used by AuthService and JwtAuthStateProvider.
    private const string TokenKey = "authToken";

    /// <inheritdoc />
    public async Task<IReadOnlyList<AssignationItem>> LoadAssignationsAsync(
        AssignationFilterDto? filter = null, CancellationToken ct = default)
    {
        var url = BuildFilterUrl(filter);

        var assignations = await SendAsync<List<AssignationDto>>(HttpMethod.Get, url, body: null, ct) ?? [];

        return await BuildItemsAsync(assignations, ct);
    }

    /// <inheritdoc />
    public async Task<PlanViewDto> LoadPlanDetailAsync(Guid planId, CancellationToken ct = default)
    {
        return await SendAsync<PlanViewDto>(HttpMethod.Get, $"{PlansUrl}/{planId}", body: null, ct)
               ?? throw new InvalidOperationException($"Plan {planId} returned an empty response.");
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PlanSummary>> LoadAssignablePlansAsync(CancellationToken ct = default)
    {
        var url = $"{PlansUrl}?Status={nameof(PlanStatus.Validated)}";

        var plans = await SendAsync<List<PlanDto>>(HttpMethod.Get, url, body: null, ct) ?? [];

        var names = await LoadUserNamesAsync(plans.Select(p => p.techId), ct);

        return plans.Select(p => ToSummary(p, names)).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<UserSummaryDto>> LoadLineOperatorsAsync(
        Guid lineId, CancellationToken ct = default)
    {
        var operators = new List<UserSummaryDto>();
        var page = 1;

        // The listing is paged: keep asking until every operator has been collected.
        while (true)
        {
            var url = $"{UsersUrl}?role=Operator&lineId={lineId}&page={page}&pageSize={UsersPageSize}";

            var result = await SendAsync<PagedResult<UserSummaryDto>>(HttpMethod.Get, url, body: null, ct)
                         ?? throw new InvalidOperationException("Operators listing returned an empty response.");

            operators.AddRange(result.Items);

            if (result.Items.Count == 0 || operators.Count >= result.TotalCount)
            {
                return operators;
            }

            page++;
        }
    }

    /// <inheritdoc />
    public async Task<AssignationItem> CreateAssignationAsync(
        AssignationCreateDto request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var created = await SendAsync<AssignationDto>(HttpMethod.Post, BaseUrl, request, ct)
                      ?? throw new InvalidOperationException("Assignation creation returned an empty response.");

        var items = await BuildItemsAsync([created], ct);
        return items[0];
    }

    /// <inheritdoc />
    public async Task CancelAssignationAsync(Guid assignationId, CancellationToken ct = default)
    {
        // The API answers 200 OK with no body; a 404 throws HttpRequestException.
        using var response = await SendCoreAsync(HttpMethod.Post, $"{BaseUrl}/{assignationId}/cancelar", body: null, ct);
    }

    /// <summary>
    /// Builds the listing URL, adding only the filter values that were set.
    /// </summary>
    private static string BuildFilterUrl(AssignationFilterDto? filter)
    {
        if (filter is null)
        {
            return BaseUrl;
        }

        var query = new List<string>();

        if (filter.id is { } id) query.Add($"id={id}");
        if (filter.planId is { } planId) query.Add($"planId={planId}");
        if (filter.operatorId is { } operatorId) query.Add($"operatorId={operatorId}");
        if (filter.lineId is { } lineId) query.Add($"lineId={lineId}");
        if (filter.date is { } date) query.Add($"date={date:yyyy-MM-dd}");

        return query.Count == 0 ? BaseUrl : $"{BaseUrl}?{string.Join('&', query)}";
    }

    /// <summary>
    /// Turns raw assignations into display items, requesting each plan and each user only once.
    /// </summary>
    private async Task<List<AssignationItem>> BuildItemsAsync(
        IReadOnlyList<AssignationDto> assignations, CancellationToken ct)
    {
        if (assignations.Count == 0)
        {
            return [];
        }

        var plans = await LoadPlansAsync(assignations.Select(a => a.planId), ct);

        // Operators and plan creators are resolved together so a user is never requested twice.
        var userIds = assignations.Select(a => a.operatorId)
            .Concat(plans.Values.Select(p => p.techId));
        var names = await LoadUserNamesAsync(userIds, ct);

        return assignations
            .Select(a => new AssignationItem(
                a.id,
                a.date,
                a.operatorId,
                names[a.operatorId],
                ToSummary(plans[a.planId], names)))
            .ToList();
    }

    /// <summary>
    /// Loads the plan of each distinct id (PLN-4), in parallel.
    /// </summary>
    private async Task<Dictionary<Guid, PlanDto>> LoadPlansAsync(IEnumerable<Guid> planIds, CancellationToken ct)
    {
        var loading = planIds.Distinct().Select(async id =>
        {
            var detail = await LoadPlanDetailAsync(id, ct);
            return detail.Plan;
        });

        var plans = await Task.WhenAll(loading);
        return plans.ToDictionary(p => p.id);
    }

    /// <summary>
    /// Loads the name of each distinct user id (USR-2), in parallel.
    /// </summary>
    private async Task<Dictionary<Guid, string>> LoadUserNamesAsync(IEnumerable<Guid> userIds, CancellationToken ct)
    {
        var loading = userIds.Distinct().Select(async id =>
        {
            var user = await SendAsync<UserDetailDto>(HttpMethod.Get, $"{UsersUrl}/{id}", body: null, ct)
                       ?? throw new InvalidOperationException($"User {id} returned an empty response.");
            return (id, user.Name);
        });

        var users = await Task.WhenAll(loading);
        return users.ToDictionary(u => u.id, u => u.Name);
    }

    private static PlanSummary ToSummary(PlanDto plan, IReadOnlyDictionary<Guid, string> userNames)
        => new(plan.id, plan.lineId, plan.techId, userNames[plan.techId], plan.creationDate);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Sends a request and deserializes the JSON response body.
    /// An empty body is read as null instead of failing in the JSON parser.
    /// </summary>
    private async Task<T?> SendAsync<T>(HttpMethod method, string url, object? body, CancellationToken ct)
    {
        using var response = await SendCoreAsync(method, url, body, ct);

        var json = await response.Content.ReadAsStringAsync(ct);
        return string.IsNullOrWhiteSpace(json) ? default : JsonSerializer.Deserialize<T>(json, JsonOptions);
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
}