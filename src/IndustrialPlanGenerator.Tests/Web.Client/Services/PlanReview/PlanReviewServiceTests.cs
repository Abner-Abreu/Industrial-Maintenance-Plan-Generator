using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.Validations;
using Sut = IndustrialPlanGenerator.Web.Client.Services.PlanReviewService.PlanReviewService;

namespace IndustrialPlanGenerator.Tests.Web.Client.Services.PlanReview;

/// <summary>
/// Contract tests for <c>PlanReviewService</c>: verifies the HTTP routes, query
/// filters, request payloads, response mapping and error translation used by the
/// Plan Review &amp; Validation page. A stub <see cref="HttpMessageHandler"/>
/// replaces the network, so the tests run without a server or a browser.
/// </summary>
public sealed class PlanReviewServiceTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly Guid PlanId = Guid.Parse("11111111-1111-4111-8111-111111111111");
    private static readonly Guid LineId = Guid.Parse("22222222-2222-4222-8222-222222222222");
    private static readonly Guid TechId = Guid.Parse("33333333-3333-4333-8333-333333333333");
    private static readonly Guid ReviewerId = Guid.Parse("44444444-4444-4444-8444-444444444444");
    private static readonly Guid ValidationId = Guid.Parse("55555555-5555-4555-8555-555555555555");
    private static readonly Guid SystemId = Guid.Parse("66666666-6666-4666-8666-666666666666");
    private static readonly Guid TaskId = Guid.Parse("77777777-7777-4777-8777-777777777777");

    // ---- Pending plans (RF-12) -------------------------------------------

    [Fact]
    public async Task GetPendingPlans_RequestsGeneratedPlans_AndReturnsThem()
    {
        var expected = new List<PlanDto> { PendingPlan() };
        var (service, handler) = CreateSut(HttpStatusCode.OK, expected);

        var result = await service.GetPendingPlansAsync();

        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal("/api/planes?status=Generated", handler.PathAndQuery);
        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Data);
    }

    [Fact]
    public async Task GetPendingPlans_OnApiFailure_ReturnsTheProblemDetail()
    {
        var (service, _) = CreateSutRaw(
            HttpStatusCode.InternalServerError,
            """{"detail":"Plans could not be loaded."}""");

        var result = await service.GetPendingPlansAsync();

        Assert.False(result.IsSuccess);
        Assert.Null(result.Data);
        Assert.Equal("Plans could not be loaded.", result.ErrorMessage);
    }

    [Fact]
    public async Task GetPendingPlans_WhenTheRequestThrows_ReturnsFailure()
    {
        var (service, _) = CreateFailingSut("Network unavailable.");

        var result = await service.GetPendingPlansAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal("Network unavailable.", result.ErrorMessage);
    }

    // ---- Plan dossier ----------------------------------------------------

    [Fact]
    public async Task GetPlanById_RequestsThePlanRoute_AndReturnsTheDossier()
    {
        var expected = PlanView();
        var (service, handler) = CreateSut(HttpStatusCode.OK, expected);

        var result = await service.GetPlanByIdAsync(PlanId);

        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal($"/api/planes/{PlanId}", handler.PathAndQuery);
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal(expected.Plan, result.Data.Plan);
        Assert.Equal(expected.Parameters, result.Data.Parameters);
        Assert.Equal(expected.PlanTasks, result.Data.PlanTasks);
        Assert.Null(result.Data.Validation);
    }

    [Fact]
    public async Task GetPlanById_OnNotFound_ReturnsFailure()
    {
        var (service, _) = CreateSutRaw(
            HttpStatusCode.NotFound,
            """{"title":"Plan not found."}""");

        var result = await service.GetPlanByIdAsync(PlanId);

        Assert.False(result.IsSuccess);
        Assert.Equal("Plan not found.", result.ErrorMessage);
    }

    // ---- Validation (RF-12) ----------------------------------------------

    [Fact]
    public async Task ValidatePlan_PostsTheDecision_AndReturnsTheStoredValidation()
    {
        var request = new ValidCreateDto(
            ValidationResult.Rejected,
            "Coverage is insufficient.",
            NewPlanRequest: true);
        var stored = new ValidationDto(
            ValidationId,
            PlanId,
            ReviewerId,
            new DateOnly(2026, 12, 11),
            "Coverage is insufficient.",
            ValidationResult.Rejected);
        var (service, handler) = CreateSut(HttpStatusCode.Created, stored);

        var result = await service.ValidatePlanAsync(PlanId, request);

        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal($"/api/planes/{PlanId}/validaciones", handler.PathAndQuery);
        Assert.Equal(request, JsonSerializer.Deserialize<ValidCreateDto>(handler.Body!, Json));
        Assert.True(result.IsSuccess);
        Assert.Equal(stored, result.Data);
    }

    [Fact]
    public async Task ValidatePlan_OnBusinessRuleViolation_ReturnsTheProblemDetail()
    {
        var request = new ValidCreateDto(ValidationResult.Approved, null, NewPlanRequest: false);
        var (service, _) = CreateSutRaw(
            HttpStatusCode.UnprocessableEntity,
            """{"detail":"The plan cannot be approved because not all criteria are met."}""");

        var result = await service.ValidatePlanAsync(PlanId, request);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "The plan cannot be approved because not all criteria are met.",
            result.ErrorMessage);
    }

    // ---- Validation history (RF-19) --------------------------------------

    public static TheoryData<Guid?, ValidationResult?, DateOnly?, string> ValidationFilterCases => new()
    {
        { null, null, null, "/api/validaciones" },
        { ReviewerId, null, null, $"/api/validaciones?reviewerId={ReviewerId}" },
        { null, ValidationResult.Rejected, null, "/api/validaciones?result=Rejected" },
        { null, null, new DateOnly(2026, 12, 11), "/api/validaciones?date=2026-12-11" },
        {
            ReviewerId,
            ValidationResult.Approved,
            new DateOnly(2026, 12, 11),
            $"/api/validaciones?reviewerId={ReviewerId}&result=Approved&date=2026-12-11"
        }
    };

    [Theory]
    [MemberData(nameof(ValidationFilterCases))]
    public async Task GetValidations_BuildsTheExpectedQueryString(
        Guid? reviewerId, ValidationResult? result, DateOnly? date, string expected)
    {
        var (service, handler) = CreateSut(HttpStatusCode.OK, new List<ValidationDto>());

        await service.GetValidationsAsync(reviewerId, result, date);

        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal(expected, handler.PathAndQuery);
    }

    [Fact]
    public async Task GetValidations_ReturnsTheRecords()
    {
        var expected = new List<ValidationDto>
        {
            new(
                ValidationId,
                PlanId,
                ReviewerId,
                new DateOnly(2026, 12, 11),
                "Approved after inspection.",
                ValidationResult.Approved)
        };
        var (service, _) = CreateSut(HttpStatusCode.OK, expected);

        var result = await service.GetValidationsAsync(null, null, null);

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Data);
    }

    [Fact]
    public async Task GetValidations_OnFailure_ReturnsTheProblemDetail()
    {
        var (service, _) = CreateSutRaw(
            HttpStatusCode.Unauthorized,
            """{"detail":"Reviewer role is required."}""");

        var result = await service.GetValidationsAsync(null, null, null);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Data);
        Assert.Equal("Reviewer role is required.", result.ErrorMessage);
    }

    // ---- Helpers ---------------------------------------------------------

    private static PlanDto PendingPlan() =>
        new(PlanId, LineId, TechId, new DateOnly(2026, 12, 10), PlanStatus.Generated, true);

    private static PlanViewDto PlanView()
    {
        var task = new PlanTaskDto(
            TaskId,
            "Inspect conveyor belt",
            MaintenanceType.Preventive,
            Criticality.High,
            SystemId);

        return new PlanViewDto(
            PendingPlan(),
            new PlanParametersDto(0.5, 0.3, 0.2, 12, 0.9),
            new List<PlanTasksinOrderDto> { new(1, task) },
            null);
    }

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
            Content = new StringContent(rawJson, Encoding.UTF8, "application/json")
        });

    /// <summary>Builds the service over a stub whose request fails before a response exists.</summary>
    private static (Sut Service, StubHandler Handler) CreateFailingSut(string message)
        => Build(() => throw new HttpRequestException(message));

    private static (Sut Service, StubHandler Handler) Build(Func<HttpResponseMessage> respond)
    {
        var handler = new StubHandler(respond);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://localhost/") };
        return (new Sut(http), handler);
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
}
