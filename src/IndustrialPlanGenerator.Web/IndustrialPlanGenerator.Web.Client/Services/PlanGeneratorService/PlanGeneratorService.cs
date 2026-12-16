using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.TaskBank;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Models;
using IndustrialPlanGenerator.Web.Client.Services.PlanGeneratorService.Models;
using Microsoft.AspNetCore.Components.Authorization;

namespace IndustrialPlanGenerator.Web.Client.Services.PlanGeneratorService;

/// <summary>
/// HTTP implementation of <see cref="IPlanGeneratorService"/>.
/// <para>
/// The page only talks to this service; it never calls the API directly. The service
/// composes the endpoints the page needs (LIN-1, USR-2, TAR-1, SIS-1, PLN-1, PLN-2),
/// converts the UI percentages to the 0-1 fractions the API expects and resolves the
/// system identifiers returned by the task endpoints to display names.
/// </para>
/// <para>
/// API failures are translated to a failed <see cref="ServiceResult{T}"/> so the page
/// can show a message without handling HTTP exceptions.
/// </para>
/// </summary>
/// <param name="http">HTTP client whose base address points to the API.</param>
/// <param name="authState">Authentication state used to obtain the signed-in technician id.</param>
public sealed class PlanGeneratorService(
    HttpClient http,
    AuthenticationStateProvider authState) : IPlanGeneratorService
{
    private const string LinesUrl = "/api/lines";
    private const string TasksUrl = "/api/tareas";
    private const string PlansUrl = "/api/planes";
    private const string UsersUrl = "/api/users";

    /// <summary>Permission a technician needs on a line to generate plans (RI-33).</summary>
    private const string GeneratePermission = "Generate";

    // Used to read responses: accepts enums sent either as text or as numbers.
    private static readonly JsonSerializerOptions ReadOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    /// <inheritdoc />
    public async Task<ServiceResult<IReadOnlyList<LineSummaryDto>>> GetLinesAsync(
        CancellationToken ct = default)
    {
        try
        {
            var technicianId = await GetCurrentTechnicianIdAsync();
            if (technicianId is null)
            {
                return ServiceResult<IReadOnlyList<LineSummaryDto>>.Failure(
                    "The signed-in technician could not be identified.");
            }

            // LIN-1 already limits the list by role for technicians; USR-2 adds the
            // per-line permission, which is what actually allows generating (RI-33).
            var linesTask = http.GetAsync(LinesUrl, ct);
            var userTask = http.GetAsync($"{UsersUrl}/{technicianId}", ct);
            await Task.WhenAll(linesTask, userTask);

            using var linesResponse = await linesTask;
            using var userResponse = await userTask;

            if (!linesResponse.IsSuccessStatusCode)
            {
                return await ApiError.HandleAsync<IReadOnlyList<LineSummaryDto>>(linesResponse);
            }

            if (!userResponse.IsSuccessStatusCode)
            {
                return await ApiError.HandleAsync<IReadOnlyList<LineSummaryDto>>(userResponse);
            }

            var lines = await ReadAsync<List<LineSummaryDto>>(linesResponse, ct) ?? [];
            var technician = await ReadAsync<UserDetailDto>(userResponse, ct);
            if (technician is null)
            {
                return ServiceResult<IReadOnlyList<LineSummaryDto>>.Failure(
                    "The signed-in technician could not be read.");
            }

            var generationLineIds = (technician.Lines ?? [])
                .Where(line => string.Equals(line.Permission, GeneratePermission, StringComparison.OrdinalIgnoreCase))
                .Select(line => line.LineId)
                .ToHashSet();

            IReadOnlyList<LineSummaryDto> visibleLines = lines
                .Where(line => generationLineIds.Contains(line.Id))
                .ToList();

            return ServiceResult<IReadOnlyList<LineSummaryDto>>.Success(visibleLines);
        }
        catch (Exception ex)
        {
            return ServiceResult<IReadOnlyList<LineSummaryDto>>.Failure(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<LineContext>> GetLineContextAsync(
        Guid lineId, CancellationToken ct = default)
    {
        try
        {
            if (lineId == Guid.Empty)
            {
                return ServiceResult<LineContext>.Failure("Select a line first.");
            }

            var tasksTask = http.GetAsync($"{TasksUrl}?lineId={lineId}", ct);
            var systemsTask = http.GetAsync($"{LinesUrl}/{lineId}/systems", ct);
            await Task.WhenAll(tasksTask, systemsTask);

            using var tasksResponse = await tasksTask;
            using var systemsResponse = await systemsTask;

            if (!tasksResponse.IsSuccessStatusCode)
            {
                return await ApiError.HandleAsync<LineContext>(tasksResponse);
            }

            if (!systemsResponse.IsSuccessStatusCode)
            {
                return await ApiError.HandleAsync<LineContext>(systemsResponse);
            }

            var tasks = await ReadAsync<List<TaskDto>>(tasksResponse, ct) ?? [];
            var systems = await ReadAsync<List<EquipmentSystemDto>>(systemsResponse, ct) ?? [];

            var systemNames = systems
                .GroupBy(system => system.Id)
                .ToDictionary(group => group.Key, group => group.First().Name);

            var generatorTasks = tasks
                .Select(task => new GeneratorTask(
                    task.id,
                    task.description,
                    task.type,
                    task.criticality,
                    task.systemId,
                    ResolveSystemName(task.systemId, systemNames)))
                .ToList();

            return ServiceResult<LineContext>.Success(new LineContext(generatorTasks, systems));
        }
        catch (Exception ex)
        {
            return ServiceResult<LineContext>.Failure(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PlanPreview>> PreviewAsync(
        PlanGenerationRequest request, CancellationToken ct = default)
    {
        try
        {
            var validationError = Validate(request);
            if (validationError is not null)
            {
                return ServiceResult<PlanPreview>.Failure(validationError);
            }

            // The preview response only carries system ids, so the systems lookup runs
            // in parallel and its failure degrades to fallback names instead of
            // discarding an otherwise valid preview.
            var previewTask = http.PostAsJsonAsync(
                $"{PlansUrl}/previsualizar", BuildBody(request), ct);
            var systemNamesTask = FetchSystemNamesAsync(request.LineId, ct);
            await Task.WhenAll(previewTask, systemNamesTask);

            using var previewResponse = await previewTask;
            var systemNames = await systemNamesTask;

            if (!previewResponse.IsSuccessStatusCode)
            {
                return await HandlePlanFailureAsync<PlanPreview>(previewResponse);
            }

            var body = await ReadAsync<PreviewResponse>(previewResponse, ct);
            if (body?.Criteria is null)
            {
                return ServiceResult<PlanPreview>.Failure("The preview could not be read.");
            }

            var previewTasks = (body.Tasks ?? [])
                .Where(item => item.Task is not null)
                .Select(item => new PreviewTask(
                    item.Order,
                    item.Task!.Id,
                    item.Task.Description,
                    item.Task.Type,
                    item.Task.Criticality,
                    item.Task.SystemId,
                    ResolveSystemName(item.Task.SystemId, systemNames)))
                .ToList();

            var counters = body.Criteria.TypeCounter ?? [];
            var typeCounts = Enum.GetValues<MaintenanceType>()
                .ToDictionary(
                    type => type,
                    type => counters.TryGetValue(type, out var count) ? count : 0);

            var criteria = new PreviewCriteria(
                body.Criteria.InsuficientTasks,
                body.Criteria.MinCriticality,
                body.Criteria.MinSysCoverage,
                body.Criteria.TotalTasks,
                body.Criteria.SystemCoverage * 100,
                typeCounts);

            return ServiceResult<PlanPreview>.Success(new PlanPreview(previewTasks, criteria));
        }
        catch (Exception ex)
        {
            return ServiceResult<PlanPreview>.Failure(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PlanDto>> CreateAsync(
        PlanGenerationRequest request, CancellationToken ct = default)
    {
        try
        {
            var validationError = Validate(request);
            if (validationError is not null)
            {
                return ServiceResult<PlanDto>.Failure(validationError);
            }

            using var response = await http.PostAsJsonAsync(PlansUrl, BuildBody(request), ct);

            if (!response.IsSuccessStatusCode)
            {
                return await HandlePlanFailureAsync<PlanDto>(response);
            }

            var plan = await ReadAsync<PlanDto>(response, ct);
            return plan is null
                ? ServiceResult<PlanDto>.Failure("The created plan could not be read.")
                : ServiceResult<PlanDto>.Success(plan);
        }
        catch (Exception ex)
        {
            return ServiceResult<PlanDto>.Failure(ex.Message);
        }
    }

    /// <summary>
    /// Validates the parts of the request the API would reject with 400, so the page
    /// shows a precise message instead of a generic error.
    /// </summary>
    /// <returns>The validation message, or <c>null</c> when the request is valid.</returns>
    private static string? Validate(PlanGenerationRequest request)
    {
        if (request.LineId == Guid.Empty)
        {
            return "Select a line before generating a plan.";
        }

        if (!request.Parameters.IsValid)
        {
            return "Check the parameters: proportions must add up to 100%, " +
                   "the number of tasks must be positive and coverage must be between 0 and 100%.";
        }

        return null;
    }

    /// <summary>
    /// Builds the request body shared by PLN-1 and PLN-2. Percentages are converted to
    /// the 0-1 fractions the API expects and enums are sent as their numeric values,
    /// because the server does not use a string enum converter.
    /// </summary>
    private static object BuildBody(PlanGenerationRequest request) => new
    {
        lineId = request.LineId,
        parameters = new
        {
            preventiveProportion = request.Parameters.PreventivePercent / 100.0,
            correctiveProportion = request.Parameters.CorrectivePercent / 100.0,
            predictiveProportion = request.Parameters.PredictivePercent / 100.0,
            totalTasks = request.Parameters.TotalTasks,
            systemCoverage = request.Parameters.SystemCoveragePercent / 100.0,
            minCrit = (int)request.Parameters.MinCriticality
        },
        // An empty list lets the algorithm choose from every task in the line.
        tasks = request.SelectedTasks.Select(task => new
        {
            id = task.Id,
            description = task.Description,
            type = (int)task.Type,
            criticality = (int)task.Criticality,
            systemId = task.SystemId
        }).ToList(),
        strategy = (int)request.Strategy
    };

    /// <summary>
    /// Maps the statuses the plan endpoints use for expected business outcomes to
    /// readable messages; anything else falls back to the shared ProblemDetails parser.
    /// </summary>
    private static Task<ServiceResult<T>> HandlePlanFailureAsync<T>(HttpResponseMessage response) =>
        response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => Task.FromResult(ServiceResult<T>.Failure(
                "You are not allowed to generate plans on this line.")),
            HttpStatusCode.UnprocessableEntity => Task.FromResult(ServiceResult<T>.Failure(
                "The line has no tasks to generate a plan from.")),
            HttpStatusCode.BadRequest => Task.FromResult(ServiceResult<T>.Failure(
                "The generation parameters were rejected by the API.")),
            _ => ApiError.HandleAsync<T>(response)
        };

    /// <summary>
    /// Loads the systems of a line as an id-to-name lookup. Lookup failures return an
    /// empty dictionary, because the preview can still be shown with fallback names.
    /// </summary>
    private async Task<IReadOnlyDictionary<Guid, string>> FetchSystemNamesAsync(
        Guid lineId, CancellationToken ct)
    {
        try
        {
            using var response = await http.GetAsync($"{LinesUrl}/{lineId}/systems", ct);
            if (!response.IsSuccessStatusCode)
            {
                return new Dictionary<Guid, string>();
            }

            var systems = await ReadAsync<List<EquipmentSystemDto>>(response, ct) ?? [];
            return systems
                .GroupBy(system => system.Id)
                .ToDictionary(group => group.Key, group => group.First().Name);
        }
        catch
        {
            // The preview is more valuable than the display names.
            return new Dictionary<Guid, string>();
        }
    }

    /// <summary>
    /// Reads the signed-in user id from the JWT claims. The API issues it as <c>sub</c>;
    /// <see cref="ClaimTypes.NameIdentifier"/> is kept as a fallback for mapped claims.
    /// </summary>
    private async Task<Guid?> GetCurrentTechnicianIdAsync()
    {
        var state = await authState.GetAuthenticationStateAsync();
        var claim = state.User.FindFirst("sub")
                    ?? state.User.FindFirst(ClaimTypes.NameIdentifier);

        return Guid.TryParse(claim?.Value, out var id) ? id : null;
    }

    /// <summary>Returns the system name, or a shortened id when it cannot be resolved.</summary>
    private static string ResolveSystemName(
        Guid systemId, IReadOnlyDictionary<Guid, string> names) =>
        names.TryGetValue(systemId, out var name) && !string.IsNullOrWhiteSpace(name)
            ? name
            : $"System {systemId.ToString()[..8]}";

    /// <summary>Returns the deserialized body, or default when the response is empty.</summary>
    private static async Task<T?> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        var body = await response.Content.ReadAsByteArrayAsync(ct);
        return body.Length == 0 ? default : JsonSerializer.Deserialize<T>(body, ReadOptions);
    }

    /// <summary>Shape of the PLN-1 response, kept private to the service.</summary>
    private sealed record PreviewResponse(
        List<TaskInOrderResponse>? Tasks,
        PreviewCriteriaResponse? Criteria);

    /// <summary>Task and its one-based order inside the preview.</summary>
    private sealed record TaskInOrderResponse(int Order, PlanTaskResponse? Task);

    /// <summary>Task data returned by the preview.</summary>
    private sealed record PlanTaskResponse(
        Guid Id,
        string Description,
        MaintenanceType Type,
        Criticality Criticality,
        Guid SystemId);

    /// <summary>Criteria verdict returned by the preview.</summary>
    private sealed record PreviewCriteriaResponse(
        bool InsuficientTasks,
        bool MinCriticality,
        bool MinSysCoverage,
        Dictionary<MaintenanceType, int>? TypeCounter,
        int TotalTasks,
        double SystemCoverage);
}
