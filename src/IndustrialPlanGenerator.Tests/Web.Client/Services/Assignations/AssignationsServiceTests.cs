using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Blazored.LocalStorage;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Common;
using IndustrialPlanGenerator.Services.Contracts.PlanAssig;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Services.PlanAssignationsService;
using IndustrialPlanGenerator.Web.Client.Services.PlanAssignationsService.Models;
using NSubstitute;

namespace IndustrialPlanGenerator.Tests.Web.Client.Services.Assignations;

public sealed class AssignationsServiceTests
{
    private static readonly Guid LineId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid SystemId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid AssignationId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid AssignationId2 = Guid.Parse("33333333-3333-3333-3333-333333333334");

    private static readonly Guid PlanId = Guid.Parse("44444444-4444-4444-4444-444444444441");
    private static readonly Guid PlanId2 = Guid.Parse("44444444-4444-4444-4444-444444444442");

    private static readonly Guid OperatorId = Guid.Parse("55555555-5555-5555-5555-555555555551");
    private static readonly Guid OperatorId2 = Guid.Parse("55555555-5555-5555-5555-555555555552");

    private static readonly Guid TechId = Guid.Parse("66666666-6666-6666-6666-666666666661");
    private static readonly Guid TechId2 = Guid.Parse("66666666-6666-6666-6666-666666666662");

    private static readonly DateOnly Today = new(2026, 12, 12);

    // Data served by the fake backend.
    private static readonly Dictionary<Guid, PlanDto> Plans = new()
    {
        [PlanId] = new(PlanId, LineId, TechId, new DateOnly(2026, 12, 1), PlanStatus.Validated, true),
        [PlanId2] = new(PlanId2, LineId, TechId2, new DateOnly(2026, 12, 5), PlanStatus.Validated, true)
    };

    private static readonly Dictionary<Guid, string> UserNames = new()
    {
        [OperatorId] = "Luis Fernandez",
        [OperatorId2] = "Ana Rodriguez",
        [TechId] = "Carlos Perez",
        [TechId2] = "Marta Gomez"
    };

    // ------------------------------ Test infrastructure ------------------------------

    /// <summary>Snapshot of a request. The service disposes the real message, so it is copied on arrival.</summary>
    private sealed record RecordedRequest(
        HttpMethod Method, Uri Uri, string? Authorization, string? ContentType, string? Body);

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
        : HttpMessageHandler
    {
        private readonly ConcurrentQueue<RecordedRequest> _requests = new();

        public IReadOnlyCollection<RecordedRequest> Requests => _requests;
        public RecordedRequest Single => Assert.Single(_requests);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
            _requests.Enqueue(new RecordedRequest(
                request.Method,
                request.RequestUri!,
                request.Headers.Authorization?.ToString(),
                request.Content?.Headers.ContentType?.MediaType,
                body));

            return await respond(request, ct);
        }
    }

    private static HttpResponseMessage Json<T>(T value, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = JsonContent.Create(value) };

    // Raw JSON, for bodies that must be written by hand ("null", empty body, partial user).
    private static HttpResponseMessage Raw(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static HttpResponseMessage Status(HttpStatusCode status) => new(status);

    private static StubHandler Respond(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        new((request, _) => Task.FromResult(respond(request)));

    /// <summary>
    /// Fake backend that answers every endpoint the service uses:
    /// the assignations listing and creation, the plan detail and the user detail.
    /// </summary>
    private static StubHandler Backend(
        IReadOnlyList<AssignationDto>? assignations = null, AssignationDto? created = null) =>
        Respond(request => BackendResponse(request, assignations, created));

    private static HttpResponseMessage BackendResponse(
        HttpRequestMessage request, IReadOnlyList<AssignationDto>? assignations, AssignationDto? created)
    {
        var path = request.RequestUri!.AbsolutePath;

        if (path == "/api/asignaciones")
        {
            return request.Method == HttpMethod.Post
                ? Json(created!, HttpStatusCode.Created)
                : Json(assignations ?? new List<AssignationDto>());
        }

        if (path.StartsWith("/api/planes/", StringComparison.Ordinal))
        {
            var id = Guid.Parse(path["/api/planes/".Length..]);
            return Plans.TryGetValue(id, out var plan)
                ? Json(PlanView(plan))
                : Status(HttpStatusCode.NotFound);
        }

        if (path.StartsWith("/api/users/", StringComparison.Ordinal))
        {
            var id = Guid.Parse(path["/api/users/".Length..]);
            return UserNames.TryGetValue(id, out var name)
                ? Raw($$"""{"id":"{{id}}","name":"{{name}}"}""")
                : Status(HttpStatusCode.NotFound);
        }

        return Status(HttpStatusCode.NotFound);
    }

    private static AssignationsService CreateService(StubHandler handler, string? token = "jwt-token")
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") };

        var storage = Substitute.For<ILocalStorageService>();
        storage.GetItemAsStringAsync("authToken", Arg.Any<CancellationToken>())!
            .Returns(new ValueTask<string>(token!));

        return new AssignationsService(http, storage);
    }

    private static PlanViewDto PlanView(PlanDto plan) => new(plan, null, [], null);

    private static AssignationDto Assignation(Guid id, Guid planId, Guid operatorId) =>
        new(id, planId, operatorId, Today);

    private static AssignationFilterDto NoFilter() => new(null, null, null, null, null);

    private static int CountRequests(StubHandler handler, string path) =>
        handler.Requests.Count(r => r.Uri.AbsolutePath == path);

    // ------------------------------ LoadAssignationsAsync (ASG-3) ------------------------------

    [Fact]
    public async Task LoadAssignationsAsync_ResolvesOperatorPlanAndCreatorNames()
    {
        var handler = Backend([Assignation(AssignationId, PlanId, OperatorId)]);

        var result = await CreateService(handler).LoadAssignationsAsync();

        var item = Assert.Single(result);
        Assert.Equal(AssignationId, item.Id);
        Assert.Equal(Today, item.Date);
        Assert.Equal(OperatorId, item.OperatorId);
        Assert.Equal("Luis Fernandez", item.OperatorName);
        Assert.Equal(new PlanSummary(PlanId, LineId, TechId, "Carlos Perez", new DateOnly(2026, 12, 1)), item.Plan);
    }

    [Fact]
    public async Task LoadAssignationsAsync_NullFilter_CallsEndpointWithoutQuery()
    {
        var handler = Respond(_ => Json(new List<AssignationDto>()));

        await CreateService(handler).LoadAssignationsAsync(null);

        Assert.Equal(HttpMethod.Get, handler.Single.Method);
        Assert.Equal("/api/asignaciones", handler.Single.Uri.PathAndQuery);
    }

    public static TheoryData<AssignationFilterDto, string> FilterCases => new()
    {
        { new(null, null, null, null, null), "/api/asignaciones" },
        { new(AssignationId, null, null, null, null), $"/api/asignaciones?id={AssignationId}" },
        { new(null, PlanId, null, null, null), $"/api/asignaciones?planId={PlanId}" },
        { new(null, null, OperatorId, null, null), $"/api/asignaciones?operatorId={OperatorId}" },
        { new(null, null, null, LineId, null), $"/api/asignaciones?lineId={LineId}" },
        { new(null, null, null, null, new DateOnly(2026, 12, 12)), "/api/asignaciones?date=2026-12-12" },
        { new(null, PlanId, OperatorId, null, null), $"/api/asignaciones?planId={PlanId}&operatorId={OperatorId}" },
        {
            new(AssignationId, PlanId, OperatorId, LineId, new DateOnly(2026, 1, 5)),
            $"/api/asignaciones?id={AssignationId}&planId={PlanId}&operatorId={OperatorId}&lineId={LineId}&date=2026-01-05"
        }
    };

    [Theory]
    [MemberData(nameof(FilterCases))]
    public async Task LoadAssignationsAsync_BuildsExpectedUrl(AssignationFilterDto filter, string expected)
    {
        var handler = Respond(_ => Json(new List<AssignationDto>()));

        await CreateService(handler).LoadAssignationsAsync(filter);

        Assert.Equal(HttpMethod.Get, handler.Single.Method);
        Assert.Equal(expected, handler.Single.Uri.PathAndQuery);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    public async Task LoadAssignationsAsync_EmptyOrNullBody_ReturnsEmptyListWithoutResolvingAnything(string body)
    {
        var handler = Respond(_ => Raw(body));

        var result = await CreateService(handler).LoadAssignationsAsync(NoFilter());

        Assert.Empty(result);
        Assert.Single(handler.Requests); // No plan or user was requested.
    }

    [Fact]
    public async Task LoadAssignationsAsync_RepeatedIds_RequestsEachPlanAndUserOnce()
    {
        // Both assignations share the plan and the operator, so the creator is the same too.
        var handler = Backend(
        [
            Assignation(AssignationId, PlanId, OperatorId),
            Assignation(AssignationId2, PlanId, OperatorId)
        ]);

        var result = await CreateService(handler).LoadAssignationsAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal(1, CountRequests(handler, "/api/asignaciones"));
        Assert.Equal(1, CountRequests(handler, $"/api/planes/{PlanId}"));
        Assert.Equal(1, CountRequests(handler, $"/api/users/{OperatorId}"));
        Assert.Equal(1, CountRequests(handler, $"/api/users/{TechId}"));
        Assert.Equal(4, handler.Requests.Count);
    }

    [Fact]
    public async Task LoadAssignationsAsync_KeepsOrderAndMatchesEachItemWithItsData()
    {
        var handler = Backend(
        [
            Assignation(AssignationId, PlanId, OperatorId),
            Assignation(AssignationId2, PlanId2, OperatorId2)
        ]);

        var result = await CreateService(handler).LoadAssignationsAsync();

        Assert.Equal([AssignationId, AssignationId2], result.Select(i => i.Id));
        Assert.Equal(["Luis Fernandez", "Ana Rodriguez"], result.Select(i => i.OperatorName));
        Assert.Equal(["Carlos Perez", "Marta Gomez"], result.Select(i => i.Plan.CreatorName));
        Assert.Equal([PlanId, PlanId2], result.Select(i => i.Plan.Id));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task LoadAssignationsAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).LoadAssignationsAsync());

        Assert.Equal(status, ex.StatusCode);
    }

    [Fact]
    public async Task LoadAssignationsAsync_PlanNotFound_ThrowsHttpRequestException()
    {
        var unknownPlan = Guid.NewGuid();
        var handler = Backend([Assignation(AssignationId, unknownPlan, OperatorId)]);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).LoadAssignationsAsync());

        Assert.Equal(HttpStatusCode.NotFound, ex.StatusCode);
    }

    [Fact]
    public async Task LoadAssignationsAsync_UserNotFound_ThrowsHttpRequestException()
    {
        var unknownOperator = Guid.NewGuid();
        var handler = Backend([Assignation(AssignationId, PlanId, unknownOperator)]);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).LoadAssignationsAsync());

        Assert.Equal(HttpStatusCode.NotFound, ex.StatusCode);
    }

    [Fact]
    public async Task LoadAssignationsAsync_EmptyUserBody_ThrowsInvalidOperation()
    {
        var handler = Respond(request => request.RequestUri!.AbsolutePath switch
        {
            "/api/asignaciones" => Json(new List<AssignationDto> { Assignation(AssignationId, PlanId, OperatorId) }),
            var p when p.StartsWith("/api/planes/", StringComparison.Ordinal) => Json(PlanView(Plans[PlanId])),
            _ => Raw("null")
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService(handler).LoadAssignationsAsync());
    }

    // ------------------------------ LoadPlanDetailAsync (PLN-4) ------------------------------

    [Fact]
    public async Task LoadPlanDetailAsync_CallsPlanEndpointAndReturnsDetail()
    {
        var tasks = new List<PlanTasksinOrderDto>
        {
            new(1, new PlanTaskDto(Guid.NewGuid(), "Check oil level", MaintenanceType.Preventive, Criticality.High, SystemId))
        };
        var expected = new PlanViewDto(Plans[PlanId], null, tasks, null);
        var handler = Respond(_ => Json(expected));

        var result = await CreateService(handler).LoadPlanDetailAsync(PlanId);

        Assert.Equal(HttpMethod.Get, handler.Single.Method);
        Assert.Equal($"/api/planes/{PlanId}", handler.Single.Uri.AbsolutePath);
        Assert.Equal(Plans[PlanId], result.Plan);
        Assert.Null(result.Parameters);
        Assert.Null(result.Validation);
        Assert.Equal(tasks, result.PlanTasks);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task LoadPlanDetailAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => CreateService(handler).LoadPlanDetailAsync(PlanId));

        Assert.Equal(status, ex.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    public async Task LoadPlanDetailAsync_EmptyOrNullBody_ThrowsInvalidOperation(string body)
    {
        var handler = Respond(_ => Raw(body));

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService(handler).LoadPlanDetailAsync(PlanId));
    }

    // ------------------------------ LoadAssignablePlansAsync (PLN-3) ------------------------------

    [Fact]
    public async Task LoadAssignablePlansAsync_AsksOnlyForValidatedPlans()
    {
        var handler = Respond(_ => Json(new List<PlanDto>()));

        await CreateService(handler).LoadAssignablePlansAsync();

        Assert.Equal(HttpMethod.Get, handler.Single.Method);
        Assert.Equal("/api/planes?Status=Validated", handler.Single.Uri.PathAndQuery);
    }

    [Fact]
    public async Task LoadAssignablePlansAsync_ReturnsSummariesWithCreatorNames()
    {
        var handler = Respond(request => request.RequestUri!.AbsolutePath == "/api/planes"
            ? Json(new List<PlanDto> { Plans[PlanId], Plans[PlanId2] })
            : BackendResponse(request, null, null));

        var result = await CreateService(handler).LoadAssignablePlansAsync();

        Assert.Equal(
        [
            new PlanSummary(PlanId, LineId, TechId, "Carlos Perez", new DateOnly(2026, 12, 1)),
            new PlanSummary(PlanId2, LineId, TechId2, "Marta Gomez", new DateOnly(2026, 12, 5))
        ], result);
    }

    [Fact]
    public async Task LoadAssignablePlansAsync_SameCreator_RequestsTheUserOnce()
    {
        var samePlans = new List<PlanDto>
        {
            Plans[PlanId],
            Plans[PlanId] with { id = PlanId2 }
        };
        var handler = Respond(request => request.RequestUri!.AbsolutePath switch
        {
            "/api/planes" => Json(samePlans),
            _ => Raw($$"""{"id":"{{TechId}}","name":"Carlos Perez"}""")
        });

        var result = await CreateService(handler).LoadAssignablePlansAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal(1, CountRequests(handler, $"/api/users/{TechId}"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    public async Task LoadAssignablePlansAsync_EmptyOrNullBody_ReturnsEmptyList(string body)
    {
        var handler = Respond(_ => Raw(body));

        Assert.Empty(await CreateService(handler).LoadAssignablePlansAsync());
        Assert.Single(handler.Requests); // No user was requested.
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task LoadAssignablePlansAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => CreateService(handler).LoadAssignablePlansAsync());

        Assert.Equal(status, ex.StatusCode);
    }

    // ------------------------------ LoadLineOperatorsAsync (USR-1) ------------------------------

    [Fact]
    public async Task LoadLineOperatorsAsync_AsksForOperatorsOfTheLine()
    {
        var page = new PagedResult<UserSummaryDto>([], 1, 100, 0);
        var handler = Respond(_ => Json(page));

        await CreateService(handler).LoadLineOperatorsAsync(LineId);

        Assert.Equal(HttpMethod.Get, handler.Single.Method);
        Assert.Equal(
            $"/api/users?role=Operator&lineId={LineId}&page=1&pageSize=100",
            handler.Single.Uri.PathAndQuery);
    }

    [Fact]
    public async Task LoadLineOperatorsAsync_SinglePage_ReturnsItems()
    {
        var items = new List<UserSummaryDto>
        {
            new(OperatorId, "Luis Fernandez", "Operator"),
            new(OperatorId2, "Ana Rodriguez", "Operator")
        };
        var handler = Respond(_ => Json(new PagedResult<UserSummaryDto>(items, 1, 100, 2)));

        var result = await CreateService(handler).LoadLineOperatorsAsync(LineId);

        Assert.Equal(items, result);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task LoadLineOperatorsAsync_SeveralPages_RequestsThemAllAndJoinsItems()
    {
        var all = Enumerable.Range(1, 150)
            .Select(i => new UserSummaryDto(Guid.NewGuid(), $"Operator {i}", "Operator"))
            .ToList();

        var handler = Respond(request =>
        {
            var query = request.RequestUri!.Query;
            return query.Contains("page=1")
                ? Json(new PagedResult<UserSummaryDto>(all.Take(100).ToList(), 1, 100, 150))
                : Json(new PagedResult<UserSummaryDto>(all.Skip(100).ToList(), 2, 100, 150));
        });

        var result = await CreateService(handler).LoadLineOperatorsAsync(LineId);

        Assert.Equal(all, result);
        Assert.Equal(2, handler.Requests.Count);
        Assert.Contains(handler.Requests, r => r.Uri.Query.Contains("page=2"));
    }

    [Fact]
    public async Task LoadLineOperatorsAsync_EmptyPageBeforeTotal_StopsInsteadOfLooping()
    {
        // The API claims more items exist but returns none: the service must not ask forever.
        var handler = Respond(_ => Json(new PagedResult<UserSummaryDto>([], 1, 100, 5)));

        var result = await CreateService(handler).LoadLineOperatorsAsync(LineId);

        Assert.Empty(result);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    public async Task LoadLineOperatorsAsync_EmptyOrNullBody_ThrowsInvalidOperation(string body)
    {
        var handler = Respond(_ => Raw(body));

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService(handler).LoadLineOperatorsAsync(LineId));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task LoadLineOperatorsAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => CreateService(handler).LoadLineOperatorsAsync(LineId));

        Assert.Equal(status, ex.StatusCode);
    }

    // ------------------------------ CreateAssignationAsync (ASG-1) ------------------------------

    [Fact]
    public async Task CreateAssignationAsync_PostsJsonWithPlanAndOperator()
    {
        var handler = Backend(created: Assignation(AssignationId, PlanId, OperatorId));

        await CreateService(handler).CreateAssignationAsync(new AssignationCreateDto(PlanId, OperatorId));

        var request = handler.Requests.First();
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/api/asignaciones", request.Uri.AbsolutePath);
        Assert.Equal("application/json", request.ContentType);

        using var doc = JsonDocument.Parse(request.Body!);
        var root = doc.RootElement;
        Assert.Equal(PlanId, root.GetProperty("planId").GetGuid());
        Assert.Equal(OperatorId, root.GetProperty("operatorId").GetGuid());
    }

    [Fact]
    public async Task CreateAssignationAsync_ReturnsItemWithResolvedNames()
    {
        var handler = Backend(created: Assignation(AssignationId, PlanId, OperatorId));

        var result = await CreateService(handler).CreateAssignationAsync(new AssignationCreateDto(PlanId, OperatorId));

        Assert.Equal(AssignationId, result.Id);
        Assert.Equal(Today, result.Date);
        Assert.Equal("Luis Fernandez", result.OperatorName);
        Assert.Equal("Carlos Perez", result.Plan.CreatorName);
        Assert.Equal(PlanId, result.Plan.Id);
        Assert.Equal(LineId, result.Plan.LineId);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task CreateAssignationAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).CreateAssignationAsync(new AssignationCreateDto(PlanId, OperatorId)));

        Assert.Equal(status, ex.StatusCode);
        Assert.Single(handler.Requests); // Nothing is resolved after a failed creation.
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    public async Task CreateAssignationAsync_EmptyOrNullBody_ThrowsInvalidOperation(string body)
    {
        var handler = Respond(_ => Raw(body, HttpStatusCode.Created));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService(handler).CreateAssignationAsync(new AssignationCreateDto(PlanId, OperatorId)));
    }

    [Fact]
    public async Task CreateAssignationAsync_NullRequest_ThrowsArgumentNull()
    {
        var handler = Respond(_ => Status(HttpStatusCode.OK));

        await Assert.ThrowsAsync<ArgumentNullException>(() => CreateService(handler).CreateAssignationAsync(null!));

        Assert.Empty(handler.Requests);
    }

    // ------------------------------ CancelAssignationAsync (ASG-2) ------------------------------

    [Fact]
    public async Task CancelAssignationAsync_PostsToCancelEndpointWithoutBody()
    {
        var handler = Respond(_ => Status(HttpStatusCode.OK));

        await CreateService(handler).CancelAssignationAsync(AssignationId);

        Assert.Equal(HttpMethod.Post, handler.Single.Method);
        Assert.Equal($"/api/asignaciones/{AssignationId}/cancelar", handler.Single.Uri.AbsolutePath);
        Assert.Null(handler.Single.Body);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task CancelAssignationAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).CancelAssignationAsync(AssignationId));

        Assert.Equal(status, ex.StatusCode);
    }

    // ------------------------------ Authentication ------------------------------

    [Fact]
    public async Task Requests_AttachBearerTokenFromStorage()
    {
        var handler = Respond(_ => Json(new List<AssignationDto>()));

        await CreateService(handler, token: "my-jwt").LoadAssignationsAsync();

        Assert.Equal("Bearer my-jwt", handler.Single.Authorization);
    }

    [Fact]
    public async Task Requests_AttachBearerTokenToEveryResolvedRequest()
    {
        var handler = Backend([Assignation(AssignationId, PlanId, OperatorId)]);

        await CreateService(handler, token: "my-jwt").LoadAssignationsAsync();

        Assert.True(handler.Requests.Count > 1);
        Assert.All(handler.Requests, r => Assert.Equal("Bearer my-jwt", r.Authorization));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Requests_WithoutToken_SendNoAuthorizationHeader(string? token)
    {
        var handler = Respond(_ => Json(new List<AssignationDto>()));

        await CreateService(handler, token).LoadAssignationsAsync();

        Assert.Null(handler.Single.Authorization);
    }

    [Fact]
    public async Task Requests_ReadTokenFromAuthTokenKey()
    {
        var handler = Respond(_ => Json(new List<AssignationDto>()));
        var storage = Substitute.For<ILocalStorageService>();
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") };

        await new AssignationsService(http, storage).LoadAssignationsAsync();

        await storage.Received(1).GetItemAsStringAsync("authToken", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Requests_DoNotLeakTokenIntoSharedHttpClientDefaults()
    {
        var handler = Respond(_ => Json(new List<AssignationDto>()));
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") };
        var storage = Substitute.For<ILocalStorageService>();
        storage.GetItemAsStringAsync("authToken", Arg.Any<CancellationToken>())!
            .Returns(new ValueTask<string>("jwt"));

        await new AssignationsService(http, storage).LoadAssignationsAsync();

        Assert.Null(http.DefaultRequestHeaders.Authorization);
    }

    // ------------------------------ Cancellation ------------------------------

    [Fact]
    public async Task CancelledToken_ThrowsOperationCancelled()
    {
        var handler = new StubHandler((_, ct) =>
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(Json(new List<AssignationDto>()));
        });
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateService(handler).LoadAssignationsAsync(null, cts.Token));
    }
}