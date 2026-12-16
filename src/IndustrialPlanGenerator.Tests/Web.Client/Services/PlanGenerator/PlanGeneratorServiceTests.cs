using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.TaskBank;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Models;
using IndustrialPlanGenerator.Web.Client.Services.PlanGeneratorService;
using IndustrialPlanGenerator.Web.Client.Services.PlanGeneratorService.Models;
using Sut = IndustrialPlanGenerator.Web.Client.Services.PlanGeneratorService.PlanGeneratorService;

namespace IndustrialPlanGenerator.Tests.Web.Client.Services.PlanGenerator;

/// <summary>
/// Contract tests for <c>PlanGeneratorService</c>: verifies the HTTP routes, query
/// filters, request payloads, response mapping and error translation used by the
/// Plan Generator page. A stub <see cref="HttpMessageHandler"/> replaces the network,
/// so the tests run without a server or a browser.
/// </summary>
public sealed class PlanGeneratorServiceTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly Guid TechId = Guid.Parse("11111111-1111-4111-8111-111111111111");
    private static readonly Guid LineId = Guid.Parse("22222222-2222-4222-8222-222222222222");
    private static readonly Guid SystemId = Guid.Parse("33333333-3333-4333-8333-333333333333");
    private static readonly Guid TaskId1 = Guid.Parse("44444444-4444-4444-8444-444444444444");
    private static readonly Guid TaskId2 = Guid.Parse("55555555-5555-4555-8555-555555555555");
    private static readonly Guid TaskId3 = Guid.Parse("66666666-6666-4666-8666-666666666666");
    private static readonly Guid PlanId = Guid.Parse("77777777-7777-4777-8777-777777777777");

    // ---- GetLinesAsync (RF-09, LIN-1 + USR-2) ------------------------------

    [Fact]
    public async Task GetLinesAsync_RequestsLinesAndUser_AndReturnsOnlyGenerationLines()
    {
        var lines = new List<LineSummaryDto>
        {
            new(LineId, "Line A - Assembly", "Assembly", 3),
            new(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), "Line B - Packaging", "Packaging", 2)
        };
        var technician = new UserDetailDto(
            TechId, "technician", "Technician", null, null, null, null,
            [
                new UserLineDto(LineId, "Generate"),
                new UserLineDto(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), "View")
            ]);

        var (service, handler) = CreateRoutingSut(request =>
            request.RequestUri!.AbsolutePath switch
            {
                "/api/lines" => JsonResponse(lines),
                "/api/users/11111111-1111-4111-8111-111111111111" => JsonResponse(technician),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound)
            });

        var result = await service.GetLinesAsync();

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Single(result.Data);
        Assert.Equal("Line A - Assembly", result.Data[0].Name);
        Assert.Equal(2, handler.Requests.Count);
        Assert.Contains("/api/lines", handler.Requests.Select(r => r.PathAndQuery));
        Assert.Contains("/api/users/11111111-1111-4111-8111-111111111111", handler.Requests.Select(r => r.PathAndQuery));
    }

    [Fact]
    public async Task GetLinesAsync_WhenTechnicianHasNoGenerationLines_ReturnsEmptyList()
    {
        var lines = new List<LineSummaryDto>
        {
            new(LineId, "Line A - Assembly", "Assembly", 3)
        };
        var technician = new UserDetailDto(
            TechId, "technician", "Technician", null, null, null, null,
            [new UserLineDto(LineId, "View")]);

        var (service, _) = CreateRoutingSut(request =>
            request.RequestUri!.AbsolutePath switch
            {
                "/api/lines" => JsonResponse(lines),
                "/api/users/11111111-1111-4111-8111-111111111111" => JsonResponse(technician),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound)
            });

        var result = await service.GetLinesAsync();

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Empty(result.Data);
    }

    [Fact]
    public async Task GetLinesAsync_WhenLinesApiFails_ReturnsProblemDetail()
    {
        var (service, _) = CreateSutRaw(
            HttpStatusCode.InternalServerError,
            """{"detail":"Lines could not be loaded."}""");

        var result = await service.GetLinesAsync();

        Assert.False(result.IsSuccess);
        Assert.Null(result.Data);
        Assert.Equal("Lines could not be loaded.", result.ErrorMessage);
    }

    [Fact]
    public async Task GetLinesAsync_WhenUserApiFails_ReturnsProblemDetail()
    {
        var (service, _) = CreateSutRaw(
            HttpStatusCode.Unauthorized,
            """{"detail":"User not found."}""");

        var result = await service.GetLinesAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal("User not found.", result.ErrorMessage);
    }

    [Fact]
    public async Task GetLinesAsync_WhenRequestThrows_ReturnsFailure()
    {
        var (service, _) = CreateFailingSut("Network unavailable.");

        var result = await service.GetLinesAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal("Network unavailable.", result.ErrorMessage);
    }

    // ---- GetLineContextAsync (TAR-1 + SIS-1) -------------------------------

    [Fact]
    public async Task GetLineContextAsync_RequestsTasksAndSystems_AndReturnsMergedContext()
    {
        var tasks = new List<TaskDto>
        {
            new(TaskId1, "Inspect robot arm joints", MaintenanceType.Preventive, Criticality.High, SystemId),
            new(TaskId2, "Replace conveyor belt", MaintenanceType.Corrective, Criticality.High, SystemId),
            new(TaskId3, "Analyze vibration spectrum", MaintenanceType.Predictive, Criticality.Medium, SystemId)
        };
        var systems = new List<EquipmentSystemDto>
        {
            new(SystemId, "Assembly Robot", "Six-axis assembly robot", "Operational")
        };

        var (service, handler) = CreateRoutingSut(request =>
            request.RequestUri!.AbsolutePath switch
            {
                "/api/tareas" => JsonResponse(tasks),
                "/api/lines/22222222-2222-4222-8222-222222222222/systems" => JsonResponse(systems),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound)
            });

        var result = await service.GetLineContextAsync(LineId);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal(3, result.Data.Tasks.Count);
        Assert.Equal(1, result.Data.Systems.Count);
        Assert.Equal("Assembly Robot", result.Data.Tasks[0].SystemName);
        Assert.Equal("Assembly Robot", result.Data.Tasks[1].SystemName);
        Assert.Equal("Assembly Robot", result.Data.Tasks[2].SystemName);
        Assert.Equal(2, handler.Requests.Count);
        Assert.Contains("/api/tareas?lineId=22222222-2222-4222-8222-222222222222", handler.Requests.Select(r => r.PathAndQuery));
        Assert.Contains("/api/lines/22222222-2222-4222-8222-222222222222/systems", handler.Requests.Select(r => r.PathAndQuery));
    }

    [Fact]
    public async Task GetLineContextAsync_WhenSystemNameMissing_UsesShortIdFallback()
    {
        var tasks = new List<TaskDto>
        {
            new(TaskId1, "Inspect robot arm joints", MaintenanceType.Preventive, Criticality.High, SystemId)
        };
        var systems = new List<EquipmentSystemDto>();

        var (service, _) = CreateRoutingSut(request =>
            request.RequestUri!.AbsolutePath switch
            {
                "/api/tareas" => JsonResponse(tasks),
                "/api/lines/22222222-2222-4222-8222-222222222222/systems" => JsonResponse(systems),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound)
            });

        var result = await service.GetLineContextAsync(LineId);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal($"System {SystemId.ToString()[..8]}", result.Data.Tasks[0].SystemName);
    }

    [Fact]
    public async Task GetLineContextAsync_WhenTasksApiFails_ReturnsProblemDetail()
    {
        var (service, _) = CreateSutRaw(
            HttpStatusCode.BadRequest,
            """{"detail":"Invalid line id."}""");

        var result = await service.GetLineContextAsync(LineId);

        Assert.False(result.IsSuccess);
        Assert.Equal("Invalid line id.", result.ErrorMessage);
    }

    [Fact]
    public async Task GetLineContextAsync_WhenSystemsApiFails_ReturnsProblemDetail()
    {
        var (service, _) = CreateSutRaw(
            HttpStatusCode.InternalServerError,
            """{"detail":"Systems could not be loaded."}""");

        var result = await service.GetLineContextAsync(LineId);

        Assert.False(result.IsSuccess);
        Assert.Equal("Systems could not be loaded.", result.ErrorMessage);
    }

    [Fact]
    public async Task GetLineContextAsync_WithEmptyGuid_ReturnsFailure()
    {
        var (service, _) = CreateSut(HttpStatusCode.OK, new List<TaskDto>());

        var result = await service.GetLineContextAsync(Guid.Empty);

        Assert.False(result.IsSuccess);
        Assert.Equal("Select a line first.", result.ErrorMessage);
    }

    // ---- PreviewAsync (PLN-1) ----------------------------------------------

    [Fact]
    public async Task PreviewAsync_ValidRequest_PostsToPreviewEndpoint_AndReturnsPreview()
    {
        var request = ValidRequest();
        var previewResponse = CreatePreviewResponse();

        var (service, handler) = CreateRoutingSut(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/api/planes/previsualizar" &&
                request.Method == HttpMethod.Post)
            {
                return JsonResponse(previewResponse);
            }

            if (request.RequestUri!.AbsolutePath == $"/api/lines/{LineId}/systems")
            {
                return JsonResponse(new List<EquipmentSystemDto>
                {
                    new(SystemId, "Assembly Robot", "Six-axis assembly robot", "Operational")
                });
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        var result = await service.PreviewAsync(request);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal(3, result.Data.Tasks.Count);
        Assert.True(result.Data.Criteria.AllCriteriaMet);

        var previewRequest = handler.Requests.First(r => r.PathAndQuery == "/api/planes/previsualizar");
        Assert.Equal(HttpMethod.Post, previewRequest.Method);
        Assert.Equal("/api/planes/previsualizar", previewRequest.PathAndQuery);

        var sentBody = JsonSerializer.Deserialize<PreviewRequestBody>(previewRequest.Body!, Json);
        Assert.NotNull(sentBody);
        Assert.Equal(LineId, sentBody!.LineId);
        Assert.Equal(50, sentBody.Parameters.PreventiveProportion * 100);
        Assert.Equal(30, sentBody.Parameters.CorrectiveProportion * 100);
        Assert.Equal(20, sentBody.Parameters.PredictiveProportion * 100);
        Assert.Equal(10, sentBody.Parameters.TotalTasks);
        Assert.Equal(0.9, sentBody.Parameters.SystemCoverage);
        Assert.Equal(1, sentBody.Parameters.MinCrit); // Criticality.Medium = 1
        Assert.Equal(0, sentBody.Strategy); // TypeAndCoverage = 0
        Assert.Equal(2, sentBody.Tasks.Count); // Only checked tasks
    }

    [Fact]
    public async Task PreviewAsync_WithEmptySelectedTasks_SendsEmptyTasksArray()
    {
        var request = ValidRequest() with { SelectedTasks = [] };
        var previewResponse = CreatePreviewResponse();

        var (service, handler) = CreateRoutingSut(request =>
            request.RequestUri!.AbsolutePath == "/api/planes/previsualizar"
                ? JsonResponse(previewResponse)
                : JsonResponse(new List<EquipmentSystemDto>
                {
                    new(SystemId, "Assembly Robot", "Six-axis assembly robot", "Operational")
                }));

        var result = await service.PreviewAsync(request);

        Assert.True(result.IsSuccess);
        var previewRequest = handler.Requests.First(r => r.PathAndQuery == "/api/planes/previsualizar");
        var sentBody = JsonSerializer.Deserialize<PreviewRequestBody>(previewRequest.Body!, Json);
        Assert.NotNull(sentBody);
        Assert.Empty(sentBody!.Tasks);
    }

    [Fact]
    public async Task PreviewAsync_WithCriticalityPriorityStrategy_SendsStrategy1()
    {
        var request = ValidRequest() with { Strategy = GenerationStrategy.CriticalityPriority };
        var previewResponse = CreatePreviewResponse();

        var (service, handler) = CreateRoutingSut(request =>
            request.RequestUri!.AbsolutePath == "/api/planes/previsualizar"
                ? JsonResponse(previewResponse)
                : JsonResponse(new List<EquipmentSystemDto>
                {
                    new(SystemId, "Assembly Robot", "Six-axis assembly robot", "Operational")
                }));

        var result = await service.PreviewAsync(request);

        Assert.True(result.IsSuccess);
        var previewRequest = handler.Requests.First(r => r.PathAndQuery == "/api/planes/previsualizar");
        var sentBody = JsonSerializer.Deserialize<PreviewRequestBody>(previewRequest.Body!, Json);
        Assert.Equal(1, sentBody!.Strategy); // CriticalityPriority = 1
    }

    [Fact]
    public async Task PreviewAsync_WhenApiReturns401_ReturnsUnauthorizedMessage()
    {
        var (service, _) = CreateSutRaw(
            HttpStatusCode.Unauthorized,
            """{"detail":"Not allowed."}""");

        var result = await service.PreviewAsync(ValidRequest());

        Assert.False(result.IsSuccess);
        Assert.Equal("You are not allowed to generate plans on this line.", result.ErrorMessage);
    }

    [Fact]
    public async Task PreviewAsync_WhenApiReturns422_ReturnsNoTasksMessage()
    {
        var (service, _) = CreateSutRaw(
            HttpStatusCode.UnprocessableEntity,
            """{"detail":"No tasks."}""");

        var result = await service.PreviewAsync(ValidRequest());

        Assert.False(result.IsSuccess);
        Assert.Equal("The line has no tasks to generate a plan from.", result.ErrorMessage);
    }

    [Fact]
    public async Task PreviewAsync_WhenApiReturns400_ReturnsBadRequestMessage()
    {
        var (service, _) = CreateSutRaw(
            HttpStatusCode.BadRequest,
            """{"detail":"Invalid parameters."}""");

        var result = await service.PreviewAsync(ValidRequest());

        Assert.False(result.IsSuccess);
        Assert.Equal("The generation parameters were rejected by the API.", result.ErrorMessage);
    }

    [Fact]
    public async Task PreviewAsync_WhenValidationFails_ReturnsValidationError()
    {
        var request = ValidRequest() with { Parameters = new GenerationParameters(0, 0, 0, 1, 100, Criticality.Low) };

        var (service, _) = CreateSut(HttpStatusCode.OK, CreatePreviewResponse());

        var result = await service.PreviewAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Contains("proportions must add up to 100", result.ErrorMessage);
    }

    [Fact]
    public async Task PreviewAsync_WhenRequestThrows_ReturnsFailure()
    {
        var (service, _) = CreateFailingSut("Network error.");

        var result = await service.PreviewAsync(ValidRequest());

        Assert.False(result.IsSuccess);
        Assert.Equal("Network error.", result.ErrorMessage);
    }

    // ---- CreateAsync (PLN-2) -----------------------------------------------

    [Fact]
    public async Task CreateAsync_ValidRequest_PostsToPlansEndpoint_AndReturnsCreatedPlan()
    {
        var request = ValidRequest();
        var createdPlan = new PlanDto(PlanId, LineId, TechId, new DateOnly(2026, 12, 15), PlanStatus.Generated, true);

        var (service, handler) = CreateSut(HttpStatusCode.Created, createdPlan);

        var result = await service.CreateAsync(request);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal(PlanId, result.Data.id);
        Assert.Equal(LineId, result.Data.lineId);
        Assert.Equal(PlanStatus.Generated, result.Data.Status);
        Assert.True(result.Data.AllCriteriaMet);
        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal("/api/planes", handler.PathAndQuery);
    }

    [Fact]
    public async Task CreateAsync_WhenApiReturns401_ReturnsUnauthorizedMessage()
    {
        var (service, _) = CreateSutRaw(
            HttpStatusCode.Unauthorized,
            """{"detail":"Not allowed."}""");

        var result = await service.CreateAsync(ValidRequest());

        Assert.False(result.IsSuccess);
        Assert.Equal("You are not allowed to generate plans on this line.", result.ErrorMessage);
    }

    [Fact]
    public async Task CreateAsync_WhenApiReturns422_ReturnsNoTasksMessage()
    {
        var (service, _) = CreateSutRaw(
            HttpStatusCode.UnprocessableEntity,
            """{"detail":"No tasks."}""");

        var result = await service.CreateAsync(ValidRequest());

        Assert.False(result.IsSuccess);
        Assert.Equal("The line has no tasks to generate a plan from.", result.ErrorMessage);
    }

    [Fact]
    public async Task CreateAsync_WhenValidationFails_ReturnsValidationError()
    {
        var request = ValidRequest() with { Parameters = new GenerationParameters(0, 0, 0, 1, 100, Criticality.Low) };

        var (service, _) = CreateSut(HttpStatusCode.OK, new PlanDto(PlanId, LineId, TechId, new DateOnly(2026, 12, 15), PlanStatus.Generated, true));

        var result = await service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Contains("proportions must add up to 100", result.ErrorMessage);
    }

    // ---- Helpers -----------------------------------------------------------

    private static PlanGenerationRequest ValidRequest() =>
        new(
            LineId,
            new GenerationParameters(50, 30, 20, 10, 90, Criticality.Medium),
            [
                new GeneratorTask(TaskId1, "Inspect robot arm joints", MaintenanceType.Preventive, Criticality.High, SystemId, "Assembly Robot"),
                new GeneratorTask(TaskId2, "Replace conveyor belt", MaintenanceType.Corrective, Criticality.High, SystemId, "Assembly Robot")
            ],
            GenerationStrategy.TypeAndCoverage);

    private static PreviewResponse CreatePreviewResponse() =>
        new(
            [
                new TaskInOrderResponse(1, new PlanTaskResponse(TaskId1, "Inspect robot arm joints", MaintenanceType.Preventive, Criticality.High, SystemId)),
                new TaskInOrderResponse(2, new PlanTaskResponse(TaskId2, "Replace conveyor belt", MaintenanceType.Corrective, Criticality.High, SystemId)),
                new TaskInOrderResponse(3, new PlanTaskResponse(TaskId3, "Analyze vibration spectrum", MaintenanceType.Predictive, Criticality.Medium, SystemId))
            ],
            new PreviewCriteriaResponse(
                false, // InsufficientTasks
                true,  // MinCriticality
                true,  // MinSysCoverage
                new Dictionary<MaintenanceType, int>
                {
                    [MaintenanceType.Preventive] = 1,
                    [MaintenanceType.Corrective] = 1,
                    [MaintenanceType.Predictive] = 1
                },
                3,     // TotalTasks
                1.0    // SystemCoverage (100%)
            ));

    // Shape of the PLN-1 response, kept private to the service.
    private sealed record PreviewResponse(
        List<TaskInOrderResponse>? Tasks,
        PreviewCriteriaResponse? Criteria);

    private sealed record TaskInOrderResponse(int Order, PlanTaskResponse? Task);

    private sealed record PlanTaskResponse(
        Guid Id,
        string Description,
        MaintenanceType Type,
        Criticality Criticality,
        Guid SystemId);

    private sealed record PreviewCriteriaResponse(
        bool InsufficientTasks,
        bool MinCriticality,
        bool MinSysCoverage,
        Dictionary<MaintenanceType, int>? TypeCounter,
        int TotalTasks,
        double SystemCoverage);

    // Shape of the request body sent to PLN-1 and PLN-2.
    private sealed record PreviewRequestBody(
        Guid LineId,
        PreviewParameters Parameters,
        List<PreviewTaskItem> Tasks,
        int Strategy);

    private sealed record PreviewParameters(
        double PreventiveProportion,
        double CorrectiveProportion,
        double PredictiveProportion,
        int TotalTasks,
        double SystemCoverage,
        int MinCrit);

    private sealed record PreviewTaskItem(
        Guid Id,
        string Description,
        int Type,
        int Criticality,
        Guid SystemId);

    /// <summary>Builds the service over a stub that answers with a status and a JSON body.</summary>
    private static (Sut Service, StubHandler Handler) CreateSut(
        HttpStatusCode status, object? body = null)
        => Build(() => new HttpResponseMessage(status)
        {
            Content = body is null ? null : JsonContent.Create(body, options: Json)
        });

    /// <summary>Same as <see cref="CreateSut"/>, but the body is sent as raw JSON text.</summary>
    private static (Sut Service, StubHandler Handler) CreateSutRaw(
        HttpStatusCode status, string rawJson)
        => Build(() => new HttpResponseMessage(status)
        {
            Content = new StringContent(rawJson, System.Text.Encoding.UTF8, "application/json")
        });

    /// <summary>Builds the service over a stub whose request fails before a response exists.</summary>
    private static (Sut Service, StubHandler Handler) CreateFailingSut(string message)
        => Build(() => throw new HttpRequestException(message));

    /// <summary>Builds the service over a stub that can answer differently per request.</summary>
    private static (Sut Service, RoutingStubHandler Handler) CreateRoutingSut(
        Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var handler = new RoutingStubHandler(respond);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://localhost/") };
        return (new Sut(http, new TestAuthStateProvider(TechId)), handler);
    }

    /// <summary>Builds a JSON response for the routing stub.</summary>
    private static HttpResponseMessage JsonResponse(
        object body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = JsonContent.Create(body, options: Json) };

    private static (Sut Service, StubHandler Handler) Build(Func<HttpResponseMessage> respond)
    {
        var handler = new StubHandler(respond);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://localhost/") };
        return (new Sut(http, new TestAuthStateProvider(TechId)), handler);
    }

    /// <summary>Replaces the network: records the last request and returns a canned response.</summary>
    private sealed class StubHandler(Func<HttpResponseMessage> respond) : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }
        public string? PathAndQuery { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken ct)
        {
            Method = request.Method;
            PathAndQuery = request.RequestUri?.PathAndQuery;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);

            return respond();
        }
    }

    /// <summary>Records every request and delegates the response to a route-aware callback.</summary>
    private sealed class RoutingStubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
        : HttpMessageHandler
    {
        public List<RecordedRequest> Requests { get; } = [];
        public HttpMethod? Method { get; private set; }
        public string? PathAndQuery { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken ct)
        {
            var body = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(ct);

            Requests.Add(new RecordedRequest(
                request.Method,
                request.RequestUri?.PathAndQuery,
                body));

            // Also track last request for assertions
            Method = request.Method;
            PathAndQuery = request.RequestUri?.PathAndQuery;
            Body = body;

            return respond(request);
        }
    }

    private sealed record RecordedRequest(HttpMethod Method, string? PathAndQuery, string? Body);

    /// <summary>Test authentication state provider that returns a fixed technician ID.</summary>
    private sealed class TestAuthStateProvider(Guid technicianId) : Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider
    {
        public override Task<Microsoft.AspNetCore.Components.Authorization.AuthenticationState> GetAuthenticationStateAsync()
        {
            var claims = new List<System.Security.Claims.Claim>
            {
                new("sub", technicianId.ToString())
            };
            var identity = new System.Security.Claims.ClaimsIdentity(claims, "test");
            var principal = new System.Security.Claims.ClaimsPrincipal(identity);
            return Task.FromResult(new Microsoft.AspNetCore.Components.Authorization.AuthenticationState(principal));
        }
    }
}