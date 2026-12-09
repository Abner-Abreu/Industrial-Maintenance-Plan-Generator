using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Blazored.LocalStorage;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.TaskBank;
using IndustrialPlanGenerator.Web.Client.Services.TaskBankService;
using NSubstitute;

namespace IndustrialPlanGenerator.Tests.Web.Client.Services.TaskBank;

public sealed class TaskBankServiceTests
{
    private static readonly Guid LineId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid SystemId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid TaskId = Guid.Parse("33333333-3333-3333-3333-333333333333");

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

    // Raw JSON, for bodies that must be written by hand (enums as text, "null", empty body).
    private static HttpResponseMessage Raw(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static HttpResponseMessage Status(HttpStatusCode status) => new(status);

    private static StubHandler Respond(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        new((request, _) => Task.FromResult(respond(request)));

    private static TaskBankService CreateService(StubHandler handler, string? token = "jwt-token")
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") };

        var storage = Substitute.For<ILocalStorageService>();
        storage.GetItemAsync<string>("authToken", Arg.Any<CancellationToken>())
            .Returns(new ValueTask<string>(token!));

        return new TaskBankService(http, storage);
    }

    private static TaskDto ExistingTask(
        MaintenanceType type = MaintenanceType.Preventive, Criticality criticality = Criticality.High) =>
        new(TaskId, "Check oil level", type, criticality, SystemId);

    private static TaskCreateDto NewTask() =>
        new("Check oil level", SystemId, MaintenanceType.Preventive, Criticality.High);

    private static TaskFilterDto NoFilter() => new(null, null, null, null);

    // ------------------------------ Lines and systems ------------------------------

    [Fact]
    public async Task GetLinesAsync_CallsLinesEndpointAndReturnsItems()
    {
        var expected = new List<LineSummaryDto> { new(LineId, "Line A", "Bottling", 3) };
        var handler = Respond(_ => Json(expected));

        var result = await CreateService(handler).GetLinesAsync();

        Assert.Equal(HttpMethod.Get, handler.Single.Method);
        Assert.Equal("/api/lines", handler.Single.Uri.AbsolutePath);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    public async Task GetLinesAsync_EmptyOrNullBody_ReturnsEmptyList(string body)
    {
        var handler = Respond(_ => Raw(body));

        Assert.Empty(await CreateService(handler).GetLinesAsync());
    }

    [Fact]
    public async Task GetSystemsAsync_CallsLineSystemsEndpointAndReturnsItems()
    {
        var expected = new List<EquipmentSystemDto> { new(SystemId, "Pump", "Main pump", "Operational") };
        var handler = Respond(_ => Json(expected));

        var result = await CreateService(handler).GetSystemsAsync(LineId);

        Assert.Equal(HttpMethod.Get, handler.Single.Method);
        Assert.Equal($"/api/lines/{LineId}/systems", handler.Single.Uri.AbsolutePath);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    public async Task GetSystemsAsync_EmptyOrNullBody_ReturnsEmptyList(string body)
    {
        var handler = Respond(_ => Raw(body));

        Assert.Empty(await CreateService(handler).GetSystemsAsync(LineId));
    }

    // ------------------------------ GetTasksAsync (TAR-1) ------------------------------

    public static TheoryData<TaskFilterDto, string> FilterCases => new()
    {
        { new(null, null, null, null), "/api/tareas" },
        { new(LineId, null, null, null), $"/api/tareas?lineId={LineId}" },
        { new(null, SystemId, null, null), $"/api/tareas?systemId={SystemId}" },
        { new(null, null, MaintenanceType.Corrective, null), "/api/tareas?type=Corrective" },
        { new(null, null, null, Criticality.Low), "/api/tareas?criticality=Low" },
        { new(LineId, null, null, Criticality.High), $"/api/tareas?lineId={LineId}&criticality=High" },
        {
            new(LineId, SystemId, MaintenanceType.Predictive, Criticality.Medium),
            $"/api/tareas?lineId={LineId}&systemId={SystemId}&type=Predictive&criticality=Medium"
        }
    };

    [Theory]
    [MemberData(nameof(FilterCases))]
    public async Task GetTasksAsync_BuildsExpectedUrl(TaskFilterDto filter, string expected)
    {
        var handler = Respond(_ => Json(new List<TaskDto>()));

        await CreateService(handler).GetTasksAsync(filter);

        Assert.Equal(HttpMethod.Get, handler.Single.Method);
        Assert.Equal(expected, handler.Single.Uri.PathAndQuery);
    }

    [Fact]
    public async Task GetTasksAsync_ReturnsDeserializedTasks()
    {
        var expected = new List<TaskDto> { ExistingTask() };
        var handler = Respond(_ => Json(expected));

        var result = await CreateService(handler).GetTasksAsync(NoFilter());

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task GetTasksAsync_ReadsEnumsSentAsText()
    {
        var body = $$"""[{"id":"{{TaskId}}","description":"Check oil level","type":"Corrective","criticality":"Low","systemId":"{{SystemId}}"}]""";
        var handler = Respond(_ => Raw(body));

        var result = await CreateService(handler).GetTasksAsync(NoFilter());

        Assert.Equal(ExistingTask(MaintenanceType.Corrective, Criticality.Low), Assert.Single(result));
    }

    [Fact]
    public async Task GetTasksAsync_ReadsEnumsSentAsNumbers()
    {
        var body = $$"""[{"id":"{{TaskId}}","description":"Check oil level","type":1,"criticality":0,"systemId":"{{SystemId}}"}]""";
        var handler = Respond(_ => Raw(body));

        var result = await CreateService(handler).GetTasksAsync(NoFilter());

        Assert.Equal(ExistingTask(MaintenanceType.Corrective, Criticality.Low), Assert.Single(result));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    public async Task GetTasksAsync_EmptyOrNullBody_ReturnsEmptyList(string body)
    {
        var handler = Respond(_ => Raw(body));

        Assert.Empty(await CreateService(handler).GetTasksAsync(NoFilter()));
    }

    // ------------------------------ CreateTaskAsync (TAR-3) ------------------------------

    [Fact]
    public async Task CreateTaskAsync_PostsJsonWithEnumsAsNumbers()
    {
        var handler = Respond(_ => Json(ExistingTask(), HttpStatusCode.Created));

        await CreateService(handler).CreateTaskAsync(NewTask());

        var request = handler.Single;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/api/tareas", request.Uri.AbsolutePath);
        Assert.Equal("application/json", request.ContentType);

        using var doc = JsonDocument.Parse(request.Body!);
        var root = doc.RootElement;
        Assert.Equal("Check oil level", root.GetProperty("description").GetString());
        Assert.Equal(SystemId, root.GetProperty("systemId").GetGuid());
        Assert.Equal((int)MaintenanceType.Preventive, root.GetProperty("type").GetInt32());
        Assert.Equal((int)Criticality.High, root.GetProperty("criticality").GetInt32());
    }

    [Theory]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.OK)]
    public async Task CreateTaskAsync_SuccessStatus_ReturnsCreatedWithTask(HttpStatusCode status)
    {
        var handler = Respond(_ => Json(ExistingTask(), status));

        var result = await CreateService(handler).CreateTaskAsync(NewTask());

        Assert.Equal(CreateTaskStatus.Created, result.Status);
        Assert.Equal(ExistingTask(), result.Task);
    }

    [Fact]
    public async Task CreateTaskAsync_Conflict_ReturnsDuplicateWithExistingTask()
    {
        var handler = Respond(_ => Json(ExistingTask(), HttpStatusCode.Conflict));

        var result = await CreateService(handler).CreateTaskAsync(NewTask());

        Assert.Equal(CreateTaskStatus.Duplicate, result.Status);
        Assert.Equal(ExistingTask(), result.Task);
    }

    [Theory]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.Conflict)]
    public async Task CreateTaskAsync_EmptyBody_ThrowsInvalidOperation(HttpStatusCode status)
    {
        var handler = Respond(_ => Raw("", status));

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService(handler).CreateTaskAsync(NewTask()));
    }

    // ------------------------------ MarkAsDuplicateAsync (TAR-6) ------------------------------

    [Fact]
    public async Task MarkAsDuplicateAsync_CallsMarkEndpointWithoutBody()
    {
        var handler = Respond(_ => Status(HttpStatusCode.OK));

        await CreateService(handler).MarkAsDuplicateAsync(TaskId);

        Assert.Equal(HttpMethod.Put, handler.Single.Method);
        Assert.Equal($"/api/tareas/{TaskId}/marcar-duplicada", handler.Single.Uri.AbsolutePath);
        Assert.Null(handler.Single.Body);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.NoContent)]
    public async Task MarkAsDuplicateAsync_SuccessStatus_ReturnsMarked(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        Assert.Equal(MarkDuplicateStatus.Marked, await CreateService(handler).MarkAsDuplicateAsync(TaskId));
    }

    [Fact]
    public async Task MarkAsDuplicateAsync_NotFound_ReturnsNotFound()
    {
        var handler = Respond(_ => Status(HttpStatusCode.NotFound));

        Assert.Equal(MarkDuplicateStatus.NotFound, await CreateService(handler).MarkAsDuplicateAsync(TaskId));
    }

    // ------------------------------ Authentication ------------------------------

    [Fact]
    public async Task Requests_AttachBearerTokenFromStorage()
    {
        var handler = Respond(_ => Json(new List<LineSummaryDto>()));

        await CreateService(handler, token: "my-jwt").GetLinesAsync();

        Assert.Equal("Bearer my-jwt", handler.Single.Authorization);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Requests_WithoutToken_SendNoAuthorizationHeader(string? token)
    {
        var handler = Respond(_ => Json(new List<LineSummaryDto>()));

        await CreateService(handler, token).GetLinesAsync();

        Assert.Null(handler.Single.Authorization);
    }

    [Fact]
    public async Task Requests_ReadTokenFromAuthTokenKey()
    {
        var handler = Respond(_ => Json(new List<LineSummaryDto>()));
        var storage = Substitute.For<ILocalStorageService>();
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") };

        await new TaskBankService(http, storage).GetLinesAsync();

        await storage.Received(1).GetItemAsync<string>("authToken", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Requests_DoNotLeakTokenIntoSharedHttpClientDefaults()
    {
        var handler = Respond(_ => Json(new List<LineSummaryDto>()));
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") };
        var storage = Substitute.For<ILocalStorageService>();
        storage.GetItemAsync<string>("authToken", Arg.Any<CancellationToken>())
            .Returns(new ValueTask<string>("jwt"));

        await new TaskBankService(http, storage).GetLinesAsync();

        Assert.Null(http.DefaultRequestHeaders.Authorization);
    }

    // ------------------------------ Error handling ------------------------------

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task GetLinesAndSystems_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));
        var service = CreateService(handler);

        var linesEx = await Assert.ThrowsAsync<HttpRequestException>(() => service.GetLinesAsync());
        var systemsEx = await Assert.ThrowsAsync<HttpRequestException>(() => service.GetSystemsAsync(LineId));

        Assert.Equal(status, linesEx.StatusCode);
        Assert.Equal(status, systemsEx.StatusCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task GetTasksAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => CreateService(handler).GetTasksAsync(NoFilter()));

        Assert.Equal(status, ex.StatusCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task CreateTaskAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => CreateService(handler).CreateTaskAsync(NewTask()));

        Assert.Equal(status, ex.StatusCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task MarkAsDuplicateAsync_UnexpectedStatus_ThrowsHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => CreateService(handler).MarkAsDuplicateAsync(TaskId));

        Assert.Equal(status, ex.StatusCode);
    }

    [Fact]
    public async Task CancelledToken_ThrowsOperationCancelled()
    {
        var handler = new StubHandler((_, ct) =>
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(Json(new List<LineSummaryDto>()));
        });
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => CreateService(handler).GetLinesAsync(cts.Token));
    }
}