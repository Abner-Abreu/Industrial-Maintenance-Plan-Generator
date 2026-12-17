using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Blazored.LocalStorage;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.PlanExec;
using IndustrialPlanGenerator.Services.Contracts.Reinspection;
using IndustrialPlanGenerator.Services.Contracts.TaskBank;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Services.ReInspectionsService;
using IndustrialPlanGenerator.Web.Client.Services.ReInspectionsService.Models;
using NSubstitute;

namespace IndustrialPlanGenerator.Tests.Web.Client.Services.ReInspections;

public sealed class ReInspectionsServiceTests
{
    private static readonly Guid LineId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid LineId2 = Guid.Parse("11111111-1111-1111-1111-111111111112");
    private static readonly Guid SystemId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid PlanId = Guid.Parse("44444444-4444-4444-4444-444444444441");
    private static readonly Guid AssignationId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static readonly Guid ReinspectionId = Guid.Parse("77777777-7777-7777-7777-777777777771");
    private static readonly Guid ReinspectionId2 = Guid.Parse("77777777-7777-7777-7777-777777777772");

    private static readonly Guid ExecutionId = Guid.Parse("88888888-8888-8888-8888-888888888881");
    private static readonly Guid ExecutionId2 = Guid.Parse("88888888-8888-8888-8888-888888888882");
    private static readonly Guid TaskId = Guid.Parse("99999999-9999-9999-9999-999999999991");
    private static readonly Guid TaskId2 = Guid.Parse("99999999-9999-9999-9999-999999999992");

    private static readonly Guid OperatorId = Guid.Parse("55555555-5555-5555-5555-555555555551");
    private static readonly Guid TechId = Guid.Parse("66666666-6666-6666-6666-666666666661");
    private static readonly Guid TechId2 = Guid.Parse("66666666-6666-6666-6666-666666666662");

    private static readonly DateOnly Today = new(2026, 12, 12);

    // Data served by the fake backend.
    private static readonly Dictionary<Guid, string> UserNames = new()
    {
        [TechId] = "Carlos Perez",
        [TechId2] = "Marta Gomez"
    };

    private static readonly Dictionary<Guid, string> TaskDescriptions = new()
    {
        [TaskId] = "Task bank: lubricate bearings",
        [TaskId2] = "Task bank: calibrate nozzle"
    };

    private static readonly List<LineSummaryDto> Lines =
    [
        new(LineId, "Packaging line", "Bottling", 4),
        new(LineId2, "Assembly line", "Assembly", 6)
    ];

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

    // Raw JSON, for bodies that must be written by hand ("null", empty body, enums as text).
    private static HttpResponseMessage Raw(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static HttpResponseMessage Status(HttpStatusCode status) => new(status);

    private static StubHandler Respond(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        new((request, _) => Task.FromResult(respond(request)));

    /// <summary>
    /// Fake backend that answers every endpoint the service uses.
    /// When <paramref name="isOperator"/> is false, the operator-only assignations answer 403.
    /// </summary>
    private static StubHandler Backend(
        IReadOnlyList<ReinspectionDto>? reinspections = null,
        bool isOperator = true,
        IReadOnlyList<ExecProgressDto>? assignations = null,
        ReinspectionDto? created = null) =>
        Respond(request => BackendResponse(request, reinspections, isOperator, assignations, created));

    private static HttpResponseMessage BackendResponse(
        HttpRequestMessage request, IReadOnlyList<ReinspectionDto>? reinspections,
        bool isOperator, IReadOnlyList<ExecProgressDto>? assignations, ReinspectionDto? created)
    {
        var path = request.RequestUri!.AbsolutePath;

        if (path == "/api/reinspecciones")
        {
            return request.Method == HttpMethod.Post
                ? Json(created!, HttpStatusCode.Created)
                : Json(reinspections ?? new List<ReinspectionDto>());
        }

        if (path.StartsWith("/api/reinspecciones/", StringComparison.Ordinal))
        {
            var id = Guid.Parse(path["/api/reinspecciones/".Length..]);
            var found = reinspections?.FirstOrDefault(r => r.id == id);
            return found is null ? Status(HttpStatusCode.NotFound) : Json(found);
        }

        if (path == "/api/lines")
        {
            return Json(Lines);
        }

        if (path == "/api/mis-asignaciones")
        {
            if (!isOperator)
            {
                return Status(HttpStatusCode.Forbidden);
            }

            var lineId = Guid.Parse(
                System.Web.HttpUtility.ParseQueryString(request.RequestUri.Query)["lineaId"]!);
            return Json(lineId == LineId
                ? assignations ?? new List<ExecProgressDto>()
                : new List<ExecProgressDto>());
        }

        if (path.StartsWith("/api/tareas/", StringComparison.Ordinal))
        {
            var id = Guid.Parse(path["/api/tareas/".Length..]);
            return TaskDescriptions.TryGetValue(id, out var description)
                ? Json(new TaskDto(id, description, MaintenanceType.Preventive, Criticality.Low, SystemId))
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

    private static ReInspectionsService CreateService(StubHandler handler, string? token = "jwt-token")
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") };

        var storage = Substitute.For<ILocalStorageService>();
        storage.GetItemAsStringAsync("authToken", Arg.Any<CancellationToken>())!
            .Returns(new ValueTask<string>(token!));

        return new ReInspectionsService(http, storage);
    }

    private static ReinspectionDto Reinspection(
        Guid id, Guid executionId, Guid taskId, Guid? techId = null,
        ReinspectionStatus status = ReinspectionStatus.Pending, string? manualResult = null) =>
        new(id, new ReinspectionExecDto(executionId, taskId, "Needs another look"), techId, Today, status, manualResult);

    private static ExecProgressDto Progress(params PlanExecutionsDto[] executions) =>
        new(new MyAssigDto(AssignationId, PlanId, Today), [.. executions]);

    private static PlanExecutionsDto Execution(
        Guid id, Guid taskId, string description, bool compliance, string? comments = null) =>
        new(id, new ExecTaskDto(taskId, description, Criticality.High, SystemId), compliance, comments, DateOnly.FromDateTime(DateTime.Now.AddDays(-7)));

    private static int CountRequests(StubHandler handler, string path) =>
        handler.Requests.Count(r => r.Uri.AbsolutePath == path);

    // ------------------------------ LoadReinspectionsAsync (REI-2) ------------------------------

    [Fact]
    public async Task LoadReinspectionsAsync_Operator_ResolvesTaskLineAndTechnicianTexts()
    {
        var handler = Backend(
            [Reinspection(ReinspectionId, ExecutionId, TaskId, TechId, ReinspectionStatus.InProgress)],
            assignations: [Progress(Execution(ExecutionId, TaskId, "Lubricate bearings", compliance: false))]);

        var result = await CreateService(handler).LoadReinspectionsAsync();

        var item = Assert.Single(result);
        Assert.Equal(ReinspectionId, item.Id);
        Assert.Equal(ExecutionId, item.ExecutionId);
        Assert.Equal(TaskId, item.TaskId);
        Assert.Equal("Lubricate bearings", item.TaskDescription);
        Assert.Equal(LineId, item.LineId);
        Assert.Equal("Packaging line", item.LineName);
        Assert.Equal("Needs another look", item.Comments);
        Assert.Equal(TechId, item.SupportTechnicianId);
        Assert.Equal("Carlos Perez", item.SupportTechnicianName);
        Assert.Equal(Today, item.Date);
        Assert.Equal(ReinspectionStatus.InProgress, item.Status);
        Assert.Null(item.ManualResult);
    }

    [Fact]
    public async Task LoadReinspectionsAsync_Operator_DoesNotQueryTheTaskBank()
    {
        var handler = Backend(
            [Reinspection(ReinspectionId, ExecutionId, TaskId)],
            assignations: [Progress(Execution(ExecutionId, TaskId, "Lubricate bearings", false))]);

        await CreateService(handler).LoadReinspectionsAsync();

        Assert.DoesNotContain(handler.Requests, r => r.Uri.AbsolutePath.StartsWith("/api/tareas/"));
    }

    [Fact]
    public async Task LoadReinspectionsAsync_Operator_ExecutionOutsideItsAssignations_LeavesTextsNull()
    {
        var handler = Backend(
            [Reinspection(ReinspectionId, ExecutionId2, TaskId2)],
            assignations: [Progress(Execution(ExecutionId, TaskId, "Lubricate bearings", false))]);

        var item = Assert.Single(await CreateService(handler).LoadReinspectionsAsync());

        Assert.Null(item.TaskDescription);
        Assert.Null(item.LineId);
        Assert.Null(item.LineName);
    }

    [Fact]
    public async Task LoadReinspectionsAsync_NotOperator_ReadsTaskDescriptionFromTheTaskBank()
    {
        var handler = Backend([Reinspection(ReinspectionId, ExecutionId, TaskId)], isOperator: false);

        var item = Assert.Single(await CreateService(handler).LoadReinspectionsAsync());

        Assert.Equal("Task bank: lubricate bearings", item.TaskDescription);
        Assert.Null(item.LineId);
        Assert.Null(item.LineName);
    }

    [Fact]
    public async Task LoadReinspectionsAsync_NotOperator_StopsAskingAssignationsAfterTheFirstForbidden()
    {
        var handler = Backend([Reinspection(ReinspectionId, ExecutionId, TaskId)], isOperator: false);

        await CreateService(handler).LoadReinspectionsAsync();

        Assert.Equal(1, CountRequests(handler, "/api/mis-asignaciones"));
    }

    [Fact]
    public async Task LoadReinspectionsAsync_NotOperator_TaskLookupFails_ReturnsItemWithNullDescription()
    {
        var handler = Backend([Reinspection(ReinspectionId, ExecutionId, Guid.NewGuid())], isOperator: false);

        var item = Assert.Single(await CreateService(handler).LoadReinspectionsAsync());

        Assert.Equal(ReinspectionId, item.Id);
        Assert.Null(item.TaskDescription);
    }

    [Fact]
    public async Task LoadReinspectionsAsync_TechnicianLookupFails_ReturnsItemWithNullName()
    {
        var unknownTech = Guid.NewGuid();
        var handler = Backend(
            [Reinspection(ReinspectionId, ExecutionId, TaskId, unknownTech)], isOperator: false);

        var item = Assert.Single(await CreateService(handler).LoadReinspectionsAsync());

        Assert.Equal(unknownTech, item.SupportTechnicianId);
        Assert.Null(item.SupportTechnicianName);
    }

    [Fact]
    public async Task LoadReinspectionsAsync_NoSupportTechnician_DoesNotQueryUsers()
    {
        var handler = Backend([Reinspection(ReinspectionId, ExecutionId, TaskId)], isOperator: false);

        var item = Assert.Single(await CreateService(handler).LoadReinspectionsAsync());

        Assert.Null(item.SupportTechnicianId);
        Assert.Null(item.SupportTechnicianName);
        Assert.DoesNotContain(handler.Requests, r => r.Uri.AbsolutePath.StartsWith("/api/users/"));
    }

    [Fact]
    public async Task LoadReinspectionsAsync_RepeatedTaskAndTechnician_RequestsEachOnce()
    {
        var handler = Backend(
            [
                Reinspection(ReinspectionId, ExecutionId, TaskId, TechId),
                Reinspection(ReinspectionId2, ExecutionId2, TaskId, TechId)
            ],
            isOperator: false);

        var result = await CreateService(handler).LoadReinspectionsAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal(1, CountRequests(handler, $"/api/tareas/{TaskId}"));
        Assert.Equal(1, CountRequests(handler, $"/api/users/{TechId}"));
    }

    [Fact]
    public async Task LoadReinspectionsAsync_KeepsOrderAndMatchesEachItemWithItsData()
    {
        var handler = Backend(
            [
                Reinspection(ReinspectionId, ExecutionId, TaskId, TechId),
                Reinspection(ReinspectionId2, ExecutionId2, TaskId2, TechId2)
            ],
            isOperator: false);

        var result = await CreateService(handler).LoadReinspectionsAsync();

        Assert.Equal([ReinspectionId, ReinspectionId2], result.Select(i => i.Id));
        Assert.Equal(
            ["Task bank: lubricate bearings", "Task bank: calibrate nozzle"],
            result.Select(i => i.TaskDescription));
        Assert.Equal(["Carlos Perez", "Marta Gomez"], result.Select(i => i.SupportTechnicianName));
    }

    [Fact]
    public async Task LoadReinspectionsAsync_NullFilter_CallsEndpointWithoutQuery()
    {
        var handler = Respond(_ => Json(new List<ReinspectionDto>()));

        await CreateService(handler).LoadReinspectionsAsync(null);

        Assert.Equal(HttpMethod.Get, handler.Single.Method);
        Assert.Equal("/api/reinspecciones", handler.Single.Uri.PathAndQuery);
    }

    public static TheoryData<ReinspectionFilterDto, string> FilterCases => new()
    {
        { new(null, null, null, null), "/api/reinspecciones" },
        { new(ReinspectionStatus.Pending, null, null, null), "/api/reinspecciones?Status=Pending" },
        { new(null, LineId, null, null), $"/api/reinspecciones?LineId={LineId}" },
        { new(null, null, OperatorId, null), $"/api/reinspecciones?OperatorId={OperatorId}" },
        { new(null, null, null, TechId), $"/api/reinspecciones?TechId={TechId}" },
        {
            new(ReinspectionStatus.Completed, LineId, null, null),
            $"/api/reinspecciones?Status=Completed&LineId={LineId}"
        },
        {
            new(ReinspectionStatus.InProgress, LineId, OperatorId, TechId),
            $"/api/reinspecciones?Status=InProgress&LineId={LineId}&OperatorId={OperatorId}&TechId={TechId}"
        }
    };

    [Theory]
    [MemberData(nameof(FilterCases))]
    public async Task LoadReinspectionsAsync_BuildsExpectedUrl(ReinspectionFilterDto filter, string expected)
    {
        var handler = Respond(_ => Json(new List<ReinspectionDto>()));

        await CreateService(handler).LoadReinspectionsAsync(filter);

        Assert.Equal(HttpMethod.Get, handler.Single.Method);
        Assert.Equal(expected, handler.Single.Uri.PathAndQuery);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    public async Task LoadReinspectionsAsync_EmptyOrNullBody_ReturnsEmptyListWithoutResolvingAnything(string body)
    {
        var handler = Respond(_ => Raw(body));

        var result = await CreateService(handler).LoadReinspectionsAsync();

        Assert.Empty(result);
        Assert.Single(handler.Requests); // No line, task or user was requested.
    }

    [Theory]
    [InlineData("1")]
    [InlineData("\"InProgress\"")]
    public async Task LoadReinspectionsAsync_StatusAsNumberOrText_IsRead(string status)
    {
        var body = $$"""
            [{"id":"{{ReinspectionId}}","exec":{"executionId":"{{ExecutionId}}","taskId":"{{TaskId}}","comments":"c"},
              "techId":null,"date":"2026-12-12","status":{{status}},"manualResult":null}]
            """;
        var handler = Respond(request => request.RequestUri!.AbsolutePath == "/api/reinspecciones"
            ? Raw(body)
            : BackendResponse(request, null, isOperator: false, null, null));

        var item = Assert.Single(await CreateService(handler).LoadReinspectionsAsync());

        Assert.Equal(ReinspectionStatus.InProgress, item.Status);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task LoadReinspectionsAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).LoadReinspectionsAsync());

        Assert.Equal(status, ex.StatusCode);
    }

    // ------------------------------ LoadReinspectionAsync (REI-3) ------------------------------

    [Fact]
    public async Task LoadReinspectionAsync_CallsDetailEndpointAndReturnsResolvedItem()
    {
        var handler = Backend(
            [Reinspection(ReinspectionId, ExecutionId, TaskId, TechId, ReinspectionStatus.Completed, "Fixed")],
            isOperator: false);

        var item = await CreateService(handler).LoadReinspectionAsync(ReinspectionId);

        Assert.Equal(HttpMethod.Get, handler.Requests.First().Method);
        Assert.Equal($"/api/reinspecciones/{ReinspectionId}", handler.Requests.First().Uri.AbsolutePath);
        Assert.Equal(ReinspectionId, item.Id);
        Assert.Equal("Task bank: lubricate bearings", item.TaskDescription);
        Assert.Equal("Carlos Perez", item.SupportTechnicianName);
        Assert.Equal(ReinspectionStatus.Completed, item.Status);
        Assert.Equal("Fixed", item.ManualResult);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task LoadReinspectionAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).LoadReinspectionAsync(ReinspectionId));

        Assert.Equal(status, ex.StatusCode);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    public async Task LoadReinspectionAsync_EmptyOrNullBody_ThrowsInvalidOperation(string body)
    {
        var handler = Respond(_ => Raw(body));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService(handler).LoadReinspectionAsync(ReinspectionId));
    }

    // ------------------------------ LoadLinesAsync (LIN-1) ------------------------------

    [Fact]
    public async Task LoadLinesAsync_CallsLinesEndpointAndReturnsLines()
    {
        var handler = Respond(_ => Json(Lines));

        var result = await CreateService(handler).LoadLinesAsync();

        Assert.Equal(HttpMethod.Get, handler.Single.Method);
        Assert.Equal("/api/lines", handler.Single.Uri.PathAndQuery);
        Assert.Equal(Lines, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    public async Task LoadLinesAsync_EmptyOrNullBody_ReturnsEmptyList(string body)
    {
        var handler = Respond(_ => Raw(body));

        Assert.Empty(await CreateService(handler).LoadLinesAsync());
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task LoadLinesAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => CreateService(handler).LoadLinesAsync());

        Assert.Equal(status, ex.StatusCode);
    }

    // ------------------------------ LoadReinspectableExecutionsAsync (EJE-1) ------------------------------

    [Fact]
    public async Task LoadReinspectableExecutionsAsync_AsksForTheAssignationsOfTheLine()
    {
        var handler = Respond(_ => Json(new List<ExecProgressDto>()));

        await CreateService(handler).LoadReinspectableExecutionsAsync(LineId);

        Assert.Equal(HttpMethod.Get, handler.Single.Method);
        Assert.Equal($"/api/mis-asignaciones?lineaId={LineId}", handler.Single.Uri.PathAndQuery);
    }

    [Fact]
    public async Task LoadReinspectableExecutionsAsync_ReturnsOnlyNonCompliantExecutions()
    {
        var handler = Respond(_ => Json(new List<ExecProgressDto>
        {
            Progress(
                Execution(ExecutionId, TaskId, "Lubricate bearings", compliance: false),
                Execution(ExecutionId2, TaskId2, "Calibrate nozzle", compliance: true))
        }));

        var result = await CreateService(handler).LoadReinspectableExecutionsAsync(LineId);

        var option = Assert.Single(result);
        Assert.Equal(ExecutionId, option.ExecutionId);
    }

    [Fact]
    public async Task LoadReinspectableExecutionsAsync_MapsEveryField()
    {
        var handler = Respond(_ => Json(new List<ExecProgressDto>
        {
            Progress(Execution(ExecutionId, TaskId, "Lubricate bearings", false, "No lubricant"))
        }));

        var result = await CreateService(handler).LoadReinspectableExecutionsAsync(LineId);

        Assert.Equal(
            new ExecutionOption(
                ExecutionId, TaskId, "Lubricate bearings", Criticality.High, PlanId, Today, "No lubricant"),
            Assert.Single(result));
    }

    [Fact]
    public async Task LoadReinspectableExecutionsAsync_SeveralAssignations_JoinsTheirExecutions()
    {
        var second = new ExecProgressDto(
            new MyAssigDto(Guid.NewGuid(), Guid.NewGuid(), Today),
            [Execution(ExecutionId2, TaskId2, "Calibrate nozzle", false)]);
        var handler = Respond(_ => Json(new List<ExecProgressDto>
        {
            Progress(Execution(ExecutionId, TaskId, "Lubricate bearings", false)),
            second
        }));

        var result = await CreateService(handler).LoadReinspectableExecutionsAsync(LineId);

        Assert.Equal([ExecutionId, ExecutionId2], result.Select(o => o.ExecutionId));
        Assert.Equal([PlanId, second.assignation.planId], result.Select(o => o.PlanId));
    }

    [Fact]
    public async Task LoadReinspectableExecutionsAsync_AllCompliant_ReturnsEmptyList()
    {
        var handler = Respond(_ => Json(new List<ExecProgressDto>
        {
            Progress(Execution(ExecutionId, TaskId, "Lubricate bearings", compliance: true))
        }));

        Assert.Empty(await CreateService(handler).LoadReinspectableExecutionsAsync(LineId));
    }

    [Fact]
    public async Task LoadReinspectableExecutionsAsync_SupersededNonCompliantExecution_IsExcluded()
    {
        // Same task: an old non-compliant execution followed by a newer compliant one.
        var handler = Respond(_ => Json(new List<ExecProgressDto>
        {
            Progress(
                Execution(ExecutionId, TaskId, "Lubricate bearings", compliance: false),
                Execution(ExecutionId2, TaskId, "Lubricate bearings", compliance: true))
        }));

        Assert.Empty(await CreateService(handler).LoadReinspectableExecutionsAsync(LineId));
    }

    [Fact]
    public async Task LoadReinspectableExecutionsAsync_SeveralNonCompliantExecutions_ReturnsOnlyLatest()
    {
        // Same task with two non-compliant executions: only the newest (highest Id) is offered.
        var handler = Respond(_ => Json(new List<ExecProgressDto>
        {
            Progress(
                Execution(ExecutionId, TaskId, "Lubricate bearings", compliance: false),
                Execution(ExecutionId2, TaskId, "Lubricate bearings", compliance: false))
        }));

        var option = Assert.Single(await CreateService(handler).LoadReinspectableExecutionsAsync(LineId));
        Assert.Equal(ExecutionId2, option.ExecutionId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    public async Task LoadReinspectableExecutionsAsync_EmptyOrNullBody_ReturnsEmptyList(string body)
    {
        var handler = Respond(_ => Raw(body));

        Assert.Empty(await CreateService(handler).LoadReinspectableExecutionsAsync(LineId));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task LoadReinspectableExecutionsAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(
        HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).LoadReinspectableExecutionsAsync(LineId));

        Assert.Equal(status, ex.StatusCode);
    }

    // ------------------------------ LoadLineTechniciansAsync (USR-8) ------------------------------

    [Fact]
    public async Task LoadLineTechniciansAsync_CallsLineTechniciansEndpointAndReturnsThem()
    {
        var technicians = new List<LineTechnicianDto>
        {
            new(TechId, "Carlos Perez", "Electrical", "Validate"),
            new(TechId2, "Marta Gomez", "Automation", "Generate")
        };
        var handler = Respond(_ => Json(technicians));

        var result = await CreateService(handler).LoadLineTechniciansAsync(LineId);

        Assert.Equal(HttpMethod.Get, handler.Single.Method);
        Assert.Equal($"/api/lines/{LineId}/technicians", handler.Single.Uri.PathAndQuery);
        Assert.Equal(technicians, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    public async Task LoadLineTechniciansAsync_EmptyOrNullBody_ReturnsEmptyList(string body)
    {
        var handler = Respond(_ => Raw(body));

        Assert.Empty(await CreateService(handler).LoadLineTechniciansAsync(LineId));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task LoadLineTechniciansAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(
        HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).LoadLineTechniciansAsync(LineId));

        Assert.Equal(status, ex.StatusCode);
    }

    // ------------------------------ CreateReinspectionAsync (REI-1) ------------------------------

    private static ReinspectionCreateDto CreateRequest(Guid? techId = null) =>
        new(new ReinspectionExecDto(ExecutionId, TaskId, "Needs another look"), techId);

    [Fact]
    public async Task CreateReinspectionAsync_PostsJsonWithExecutionAndTechnician()
    {
        var handler = Backend(
            isOperator: true,
            assignations: [Progress(Execution(ExecutionId, TaskId, "Lubricate bearings", false))],
            created: Reinspection(ReinspectionId, ExecutionId, TaskId, TechId));

        await CreateService(handler).CreateReinspectionAsync(CreateRequest(TechId));

        var request = handler.Requests.First();
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/api/reinspecciones", request.Uri.AbsolutePath);
        Assert.Equal("application/json", request.ContentType);

        using var doc = JsonDocument.Parse(request.Body!);
        var root = doc.RootElement;
        var execution = root.GetProperty("execution");
        Assert.Equal(ExecutionId, execution.GetProperty("executionId").GetGuid());
        Assert.Equal(TaskId, execution.GetProperty("taskId").GetGuid());
        Assert.Equal("Needs another look", execution.GetProperty("comments").GetString());
        Assert.Equal(TechId, root.GetProperty("techId").GetGuid());
    }

    [Fact]
    public async Task CreateReinspectionAsync_WithoutTechnician_SendsNullTechId()
    {
        var handler = Backend(created: Reinspection(ReinspectionId, ExecutionId, TaskId));

        await CreateService(handler).CreateReinspectionAsync(CreateRequest());

        using var doc = JsonDocument.Parse(handler.Requests.First().Body!);
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("techId").ValueKind);
    }

    [Fact]
    public async Task CreateReinspectionAsync_ReturnsItemWithResolvedTexts()
    {
        var handler = Backend(
            isOperator: true,
            assignations: [Progress(Execution(ExecutionId, TaskId, "Lubricate bearings", false))],
            created: Reinspection(ReinspectionId, ExecutionId, TaskId, TechId));

        var result = await CreateService(handler).CreateReinspectionAsync(CreateRequest(TechId));

        Assert.Equal(ReinspectionId, result.Id);
        Assert.Equal("Lubricate bearings", result.TaskDescription);
        Assert.Equal("Packaging line", result.LineName);
        Assert.Equal("Carlos Perez", result.SupportTechnicianName);
        Assert.Equal(ReinspectionStatus.Pending, result.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    public async Task CreateReinspectionAsync_CreatedWithoutReinspection_IsTreatedAsRejection(string body)
    {
        // The API does not return 422 yet: a rejected request falls through to 201 with no reinspection.
        var handler = Respond(_ => Raw(body, HttpStatusCode.Created));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).CreateReinspectionAsync(CreateRequest()));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, ex.StatusCode);
        Assert.Single(handler.Requests); // Nothing is resolved after a rejection.
    }

    [Fact]
    public async Task CreateReinspectionAsync_EmptyReinspectionId_IsTreatedAsRejection()
    {
        var handler = Respond(_ => Json(
            Reinspection(Guid.Empty, ExecutionId, TaskId), HttpStatusCode.Created));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).CreateReinspectionAsync(CreateRequest()));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, ex.StatusCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task CreateReinspectionAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(
        HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).CreateReinspectionAsync(CreateRequest()));

        Assert.Equal(status, ex.StatusCode);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task CreateReinspectionAsync_NullRequest_ThrowsArgumentNull()
    {
        var handler = Respond(_ => Status(HttpStatusCode.OK));

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => CreateService(handler).CreateReinspectionAsync(null!));

        Assert.Empty(handler.Requests);
    }

    // ------------------------------ UpdateStatusAsync (REI-5) ------------------------------

    [Theory]
    [InlineData(ReinspectionStatus.Pending, ReinspectionStatus.InProgress)]
    [InlineData(ReinspectionStatus.InProgress, ReinspectionStatus.Completed)]
    public async Task UpdateStatusAsync_PutsTheStatusEndpointWithTheTargetStatusInTheQuery(
        ReinspectionStatus _, ReinspectionStatus target)
    {
        var handler = Respond(_ => Status(HttpStatusCode.OK));

        await CreateService(handler).UpdateStatusAsync(ReinspectionId, target);

        Assert.Equal(HttpMethod.Put, handler.Single.Method);
        Assert.Equal($"/api/reinspecciones/{ReinspectionId}/estado", handler.Single.Uri.AbsolutePath);
        Assert.Equal($"status={target}", handler.Single.Uri.Query.TrimStart('?'));
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task UpdateStatusAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).UpdateStatusAsync(ReinspectionId, ReinspectionStatus.InProgress));

        Assert.Equal(status, ex.StatusCode);
    }

    // ------------------------------ RecordResultAsync (REI-4) ------------------------------

    [Fact]
    public async Task RecordResultAsync_PostsResultToTheResultEndpoint()
    {
        var handler = Respond(_ => Status(HttpStatusCode.OK));

        await CreateService(handler).RecordResultAsync(ReinspectionId, new ReinspectionResultDto("Belt replaced"));

        Assert.Equal(HttpMethod.Post, handler.Single.Method);
        Assert.Equal($"/api/reinspecciones/{ReinspectionId}/resultado", handler.Single.Uri.AbsolutePath);
        Assert.Equal("application/json", handler.Single.ContentType);

        using var doc = JsonDocument.Parse(handler.Single.Body!);
        Assert.Equal("Belt replaced", doc.RootElement.GetProperty("manualResult").GetString());
    }

    [Fact]
    public async Task RecordResultAsync_NullManualResult_SendsNull()
    {
        var handler = Respond(_ => Status(HttpStatusCode.OK));

        await CreateService(handler).RecordResultAsync(ReinspectionId, new ReinspectionResultDto(null));

        using var doc = JsonDocument.Parse(handler.Single.Body!);
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("manualResult").ValueKind);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task RecordResultAsync_ErrorStatus_ThrowsHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).RecordResultAsync(ReinspectionId, new ReinspectionResultDto("Done")));

        Assert.Equal(status, ex.StatusCode);
    }

    [Fact]
    public async Task RecordResultAsync_NullResult_ThrowsArgumentNull()
    {
        var handler = Respond(_ => Status(HttpStatusCode.OK));

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => CreateService(handler).RecordResultAsync(ReinspectionId, null!));

        Assert.Empty(handler.Requests);
    }

    // ------------------------------ Authentication ------------------------------

    [Fact]
    public async Task Requests_AttachBearerTokenFromStorage()
    {
        var handler = Respond(_ => Json(new List<ReinspectionDto>()));

        await CreateService(handler, token: "my-jwt").LoadReinspectionsAsync();

        Assert.Equal("Bearer my-jwt", handler.Single.Authorization);
    }

    [Fact]
    public async Task Requests_AttachBearerTokenToEveryResolvedRequest()
    {
        var handler = Backend(
            [Reinspection(ReinspectionId, ExecutionId, TaskId, TechId)],
            assignations: [Progress(Execution(ExecutionId, TaskId, "Lubricate bearings", false))]);

        await CreateService(handler, token: "my-jwt").LoadReinspectionsAsync();

        Assert.True(handler.Requests.Count > 1);
        Assert.All(handler.Requests, r => Assert.Equal("Bearer my-jwt", r.Authorization));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Requests_WithoutToken_SendNoAuthorizationHeader(string? token)
    {
        var handler = Respond(_ => Json(new List<ReinspectionDto>()));

        await CreateService(handler, token).LoadReinspectionsAsync();

        Assert.Null(handler.Single.Authorization);
    }

    [Fact]
    public async Task Requests_ReadTokenFromAuthTokenKey()
    {
        var handler = Respond(_ => Json(new List<ReinspectionDto>()));
        var storage = Substitute.For<ILocalStorageService>();
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") };

        await new ReInspectionsService(http, storage).LoadReinspectionsAsync();

        await storage.Received(1).GetItemAsStringAsync("authToken", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Requests_DoNotLeakTokenIntoSharedHttpClientDefaults()
    {
        var handler = Respond(_ => Json(new List<ReinspectionDto>()));
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") };
        var storage = Substitute.For<ILocalStorageService>();
        storage.GetItemAsStringAsync("authToken", Arg.Any<CancellationToken>())!
            .Returns(new ValueTask<string>("jwt"));

        await new ReInspectionsService(http, storage).LoadReinspectionsAsync();

        Assert.Null(http.DefaultRequestHeaders.Authorization);
    }

    // ------------------------------ Cancellation ------------------------------

    [Fact]
    public async Task CancelledToken_ThrowsOperationCancelled()
    {
        var handler = new StubHandler((_, ct) =>
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(Json(new List<ReinspectionDto>()));
        });
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateService(handler).LoadReinspectionsAsync(null, cts.Token));
    }
}