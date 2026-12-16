using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.PlanExec;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Web.Client.Components.Table;
using IndustrialPlanGenerator.Web.Client.Services.MyPlansService;
using IndustrialPlanGenerator.Web.Client.Services.MyPlansService.Models;

namespace IndustrialPlanGenerator.Tests.Web.Client.Services.MyPlans;

public sealed class MyPlansServiceTests
{
    private static readonly Guid LineId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid SystemId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid TechId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static readonly Guid PlanId = Guid.Parse("44444444-4444-4444-4444-444444444441");
    private static readonly Guid PlanId2 = Guid.Parse("44444444-4444-4444-4444-444444444442");

    private static readonly Guid AssignmentId = Guid.Parse("55555555-5555-5555-5555-555555555551");
    private static readonly Guid AssignmentId2 = Guid.Parse("55555555-5555-5555-5555-555555555552");

    private static readonly Guid TaskId1 = Guid.Parse("66666666-6666-6666-6666-666666666661");
    private static readonly Guid TaskId2 = Guid.Parse("66666666-6666-6666-6666-666666666662");
    private static readonly Guid TaskId3 = Guid.Parse("66666666-6666-6666-6666-666666666663");
    private static readonly Guid TaskId4 = Guid.Parse("66666666-6666-6666-6666-666666666664");

    // Execution ids are time ordered, so the service lists them newest first.
    private static readonly Guid ExecutionIdOld = Guid.Parse("77777777-7777-7777-7777-777777777771");
    private static readonly Guid ExecutionIdNew = Guid.Parse("77777777-7777-7777-7777-777777777772");

    private static readonly DateOnly AssignedOn = new(2026, 12, 10);
    private static readonly DateOnly PlanCreationDate = new(2026, 12, 1);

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

    private static HttpResponseMessage Raw(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static HttpResponseMessage Status(HttpStatusCode status) => new(status);

    private static StubHandler Respond(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        new((request, _) => Task.FromResult(respond(request)));

    private static MyPlansService CreateService(StubHandler handler)
        => new(new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") });

    private static int CountRequests(StubHandler handler, string path) =>
        handler.Requests.Count(r => r.Uri.AbsolutePath == path);

    // ------------------------------ Test data ------------------------------

    private static ExecTaskDto ExecTask(
        Guid taskId,
        string description = "Check oil level",
        Criticality criticality = Criticality.High) =>
        new(taskId, description, criticality, SystemId);

    private static PlanTaskDto PlanTask(
        Guid taskId,
        string description = "Check oil level",
        MaintenanceType type = MaintenanceType.Preventive,
        Criticality criticality = Criticality.High) =>
        new(taskId, description, type, criticality, SystemId);

    private static PlanViewDto PlanView(Guid planId, params PlanTasksinOrderDto[] tasks) =>
        new(
            new PlanDto(planId, LineId, TechId, PlanCreationDate, PlanStatus.Validated, true),
            null,
            [.. tasks],
            null);

    private static ExecProgressDto Progress(
        Guid assignmentId,
        Guid planId,
        DateOnly assignedOn,
        params PlanExecutionsDto[] executions) =>
        new(new MyAssigDto(assignmentId, planId, assignedOn), [.. executions]);

    private static List<LineSummaryDto> Lines() =>
        [new(LineId, "Line A - Assembly", "Assembly", 2)];

    /// <summary>
    /// Fake backend that answers the endpoints used by the service:
    /// the operator progress, the line names and the plan detail.
    /// </summary>
    private static StubHandler Backend(
        IReadOnlyList<ExecProgressDto>? progress = null,
        IReadOnlyDictionary<Guid, PlanViewDto>? plans = null,
        IReadOnlyList<LineSummaryDto>? lines = null,
        PlanExecutionsDto? created = null) =>
        Respond(request => BackendResponse(request, progress, plans, lines, created));

    private static HttpResponseMessage BackendResponse(
        HttpRequestMessage request,
        IReadOnlyList<ExecProgressDto>? progress,
        IReadOnlyDictionary<Guid, PlanViewDto>? plans,
        IReadOnlyList<LineSummaryDto>? lines,
        PlanExecutionsDto? created)
    {
        var path = request.RequestUri!.AbsolutePath;

        if (path == "/api/mis-asignaciones")
        {
            return Json(progress ?? []);
        }

        if (path == "/api/lines")
        {
            return Json(lines ?? []);
        }

        if (path.StartsWith("/api/planes/", StringComparison.Ordinal))
        {
            var id = Guid.Parse(path["/api/planes/".Length..]);
            return plans is not null && plans.TryGetValue(id, out var plan)
                ? Json(plan)
                : Status(HttpStatusCode.NotFound);
        }

        if (path.StartsWith("/api/asignaciones/", StringComparison.Ordinal)
            && request.Method == HttpMethod.Post
            && created is not null)
        {
            return Json(created, HttpStatusCode.Created);
        }

        return Status(HttpStatusCode.NotFound);
    }

    // ------------------------------ LoadMyPlansAsync (EJE-1 + PLN-4 + LIN-1) ------------------------------

    [Fact]
    public async Task LoadMyPlansAsync_MergesPlanTasksExecutionsAndLineNames()
    {
        var progress = new[]
        {
            Progress(
                AssignmentId,
                PlanId,
                AssignedOn,
                new PlanExecutionsDto(ExecutionIdNew, ExecTask(TaskId1), true, "Oil topped up.", new DateOnly(2026, 1, 10)),
                new PlanExecutionsDto(ExecutionIdOld, ExecTask(TaskId1), false, "Level was low.", new DateOnly(2026, 1, 5)),
                new PlanExecutionsDto(
                    Guid.Parse("77777777-7777-7777-7777-777777777773"),
                    ExecTask(TaskId2, "Inspect drive belts", Criticality.Medium),
                    false,
                    "Belt worn.",
                    new DateOnly(2026, 1, 8)))
        };

        var plans = new Dictionary<Guid, PlanViewDto>
        {
            [PlanId] = PlanView(
                PlanId,
                new PlanTasksinOrderDto(2, PlanTask(
                    TaskId2, "Inspect drive belts", MaintenanceType.Corrective, Criticality.Medium)),
                new PlanTasksinOrderDto(1, PlanTask(TaskId1)),
                new PlanTasksinOrderDto(3, PlanTask(TaskId3, "Lubricate bearings", criticality: Criticality.Low)))
        };

        var handler = Backend(progress, plans, Lines());

        var result = await CreateService(handler).LoadMyPlansAsync();

        Assert.True(result.IsSuccess);
        var plan = Assert.Single(result.Data!);
        Assert.Equal(AssignmentId, plan.AssignmentId);
        Assert.Equal(PlanId, plan.PlanId);
        Assert.Equal("Line A - Assembly", plan.LineName);
        Assert.Equal(AssignedOn, plan.AssignedOn);
        Assert.Equal(3, plan.TotalTasks);
        Assert.Equal(1, plan.CompletedTasks);
        Assert.Equal([TaskId1, TaskId2, TaskId3], plan.Tasks.Select(t => t.Id));

        var completed = plan.Tasks[0];
        Assert.Equal(TaskExecutionState.Completed, completed.State);
        Assert.Equal([ExecutionIdNew, ExecutionIdOld], completed.Executions.Select(e => e.Id));
        Assert.Equal("Oil topped up.", completed.Executions[0].Observations);
        Assert.Equal(new DateOnly(2026, 1, 10), completed.Executions[0].Date);

        Assert.Equal(TaskExecutionState.NotCompleted, plan.Tasks[1].State);
        Assert.Equal(TaskExecutionState.Pending, plan.Tasks[2].State);

        Assert.Equal(1, CountRequests(handler, "/api/mis-asignaciones"));
        Assert.Equal(1, CountRequests(handler, "/api/lines"));
        Assert.Equal(1, CountRequests(handler, $"/api/planes/{PlanId}"));
    }

    [Fact]
    public async Task LoadMyPlansAsync_SortsPlansByAssignmentDateNewestFirst()
    {
        var progress = new[]
        {
            Progress(AssignmentId, PlanId, AssignedOn),
            Progress(AssignmentId2, PlanId2, AssignedOn.AddDays(2))
        };

        var plans = new Dictionary<Guid, PlanViewDto>
        {
            [PlanId] = PlanView(PlanId, new PlanTasksinOrderDto(1, PlanTask(TaskId1))),
            [PlanId2] = PlanView(PlanId2, new PlanTasksinOrderDto(1, PlanTask(TaskId4)))
        };

        var result = await CreateService(Backend(progress, plans, Lines())).LoadMyPlansAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(
            [AssignmentId2, AssignmentId],
            result.Data!.Select(plan => plan.AssignmentId));
    }

    [Fact]
    public async Task LoadMyPlansAsync_LineLookupFails_UsesFallbackName()
    {
        var progress = new[] { Progress(AssignmentId, PlanId, AssignedOn) };
        var plans = new Dictionary<Guid, PlanViewDto>
        {
            [PlanId] = PlanView(PlanId, new PlanTasksinOrderDto(1, PlanTask(TaskId1)))
        };

        var handler = Respond(request => request.RequestUri!.AbsolutePath switch
        {
            "/api/mis-asignaciones" => Json(progress),
            "/api/lines" => Status(HttpStatusCode.InternalServerError),
            var path when path.StartsWith("/api/planes/", StringComparison.Ordinal) =>
                Json(plans[PlanId]),
            _ => Status(HttpStatusCode.NotFound)
        });

        var result = await CreateService(handler).LoadMyPlansAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal("Unknown line", Assert.Single(result.Data!).LineName);
    }

    [Fact]
    public async Task LoadMyPlansAsync_ProgressRequestFails_ReturnsFailure()
    {
        var handler = Respond(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = JsonContent.Create(new { detail = "Assignments are unavailable." })
        });

        var result = await CreateService(handler).LoadMyPlansAsync();

        Assert.False(result.IsSuccess);
        Assert.Null(result.Data);
        Assert.Equal("Assignments are unavailable.", result.ErrorMessage);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task LoadMyPlansAsync_PlanDetailFails_ReturnsFailure()
    {
        var progress = new[] { Progress(AssignmentId, PlanId, AssignedOn) };
        var handler = Respond(request => request.RequestUri!.AbsolutePath switch
        {
            "/api/mis-asignaciones" => Json(progress),
            "/api/lines" => Json(Lines()),
            _ => new HttpResponseMessage(HttpStatusCode.Forbidden)
            {
                Content = JsonContent.Create(new { detail = "The plan is not available." })
            }
        });

        var result = await CreateService(handler).LoadMyPlansAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal("The plan is not available.", result.ErrorMessage);
    }

    [Fact]
    public async Task LoadMyPlansAsync_NoAssignments_ReturnsEmptyList()
    {
        var handler = Backend(progress: []);

        var result = await CreateService(handler).LoadMyPlansAsync();

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Data!);
        Assert.Equal(2, handler.Requests.Count); // Progress and line names only.
    }

    // ------------------------------ RecordExecutionAsync (EJE-3) ------------------------------

    [Fact]
    public async Task RecordExecutionAsync_PostsExpectedBodyAndMapsResponse()
    {
        var created = new PlanExecutionsDto(
            ExecutionIdNew,
            ExecTask(TaskId1),
            true,
            "Oil changed.",
            new DateOnly(2026, 1, 12));
        var handler = Backend(created: created);

        var result = await CreateService(handler).RecordExecutionAsync(
            AssignmentId,
            TaskId1,
            completed: true,
            observations: "Oil changed.");

        Assert.True(result.IsSuccess);
        var execution = result.Data!;
        Assert.Equal(ExecutionIdNew, execution.Id);
        Assert.Equal(new DateOnly(2026, 1, 12), execution.Date);
        Assert.True(execution.Completed);
        Assert.Equal("Oil changed.", execution.Observations);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal($"/api/asignaciones/{AssignmentId}/ejecuciones", request.Uri.AbsolutePath);
        Assert.Equal("application/json", request.ContentType);

        using var document = JsonDocument.Parse(request.Body!);
        var body = document.RootElement;
        Assert.Equal(TaskId1, body.GetProperty("taskId").GetGuid());
        Assert.True(body.GetProperty("fulfilled").GetBoolean());
        Assert.Equal("Oil changed.", body.GetProperty("comments").GetString());
    }

    [Fact]
    public async Task RecordExecutionAsync_Conflict_ReturnsAlreadyCompletedMessage()
    {
        var handler = Respond(_ => Status(HttpStatusCode.Conflict));

        var result = await CreateService(handler).RecordExecutionAsync(
            AssignmentId,
            TaskId1,
            completed: true,
            observations: string.Empty);

        Assert.False(result.IsSuccess);
        Assert.Equal("This task is already recorded as completed.", result.ErrorMessage);
    }

    [Fact]
    public async Task RecordExecutionAsync_UnprocessableEntity_ReturnsAssignmentMessage()
    {
        var handler = Respond(_ => Status(HttpStatusCode.UnprocessableEntity));

        var result = await CreateService(handler).RecordExecutionAsync(
            AssignmentId,
            TaskId1,
            completed: true,
            observations: string.Empty);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "The assignment is no longer active or the task does not belong to its plan.",
            result.ErrorMessage);
    }

    [Fact]
    public async Task RecordExecutionAsync_ServerError_ReturnsApiDetail()
    {
        var handler = Respond(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = JsonContent.Create(new { detail = "The execution could not be saved." })
        });

        var result = await CreateService(handler).RecordExecutionAsync(
            AssignmentId,
            TaskId1,
            completed: false,
            observations: "Attempt failed.");

        Assert.False(result.IsSuccess);
        Assert.Equal("The execution could not be saved.", result.ErrorMessage);
    }

    [Fact]
    public async Task RecordExecutionAsync_NullBody_ReturnsMissingExecutionMessage()
    {
        var handler = Respond(_ => Raw("null", HttpStatusCode.Created));

        var result = await CreateService(handler).RecordExecutionAsync(
            AssignmentId,
            TaskId1,
            completed: true,
            observations: string.Empty);

        Assert.False(result.IsSuccess);
        Assert.Equal("The server did not return the recorded execution.", result.ErrorMessage);
    }

    // ------------------------------ ExportTasksPdfAsync (RF-23) ------------------------------

    [Fact]
    public async Task ExportTasksPdfAsync_PostsSnapshotAndReturnsPdf()
    {
        var pdf = new byte[] { 1, 2, 3, 4 };
        var handler = Respond(request => request.RequestUri!.AbsolutePath == "/api/table/pdf"
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(pdf) }
            : Status(HttpStatusCode.NotFound));

        var snapshot = new TableSnapshot(
            ["Task", "Status"],
            new List<IReadOnlyList<string>> { new[] { "1. Check oil level", "Completed" } },
            1,
            true);

        var result = await CreateService(handler).ExportTasksPdfAsync(
            snapshot,
            "My Plans - Line A & B");

        Assert.True(result.IsSuccess);
        Assert.Equal(pdf, result.Data);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(
            "/api/table/pdf?title=My%20Plans%20-%20Line%20A%20%26%20B",
            request.Uri.PathAndQuery);

        using var document = JsonDocument.Parse(request.Body!);
        var body = document.RootElement;
        Assert.Equal("Task", body.GetProperty("headers")[0].GetString());
        Assert.Equal("1. Check oil level", body.GetProperty("rows")[0][0].GetString());
        Assert.Equal(1, body.GetProperty("sortColumn").GetInt32());
        Assert.True(body.GetProperty("descending").GetBoolean());
    }

    [Fact]
    public async Task ExportTasksPdfAsync_ServerError_ReturnsApiDetail()
    {
        var handler = Respond(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = JsonContent.Create(new { detail = "The table could not be exported." })
        });

        var snapshot = new TableSnapshot(["Task"], [], null, false);

        var result = await CreateService(handler).ExportTasksPdfAsync(snapshot, "My Plans");

        Assert.False(result.IsSuccess);
        Assert.Equal("The table could not be exported.", result.ErrorMessage);
    }

    [Fact]
    public async Task ExportTasksPdfAsync_NullSnapshot_ThrowsArgumentNullException()
    {
        var handler = Respond(_ => Status(HttpStatusCode.OK));

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => CreateService(handler).ExportTasksPdfAsync(null!, "My Plans"));
    }

    [Fact]
    public async Task MockExportTasksPdfAsync_UsesServerExporter()
    {
        var pdf = new byte[] { 1, 2, 3, 4 };
        var handler = Respond(request => request.RequestUri!.AbsolutePath == "/api/table/pdf"
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(pdf) }
            : Status(HttpStatusCode.NotFound));

        var service = new MockMyPlansService(
            new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") });

        var snapshot = new TableSnapshot(
            ["Task"],
            new List<IReadOnlyList<string>> { new[] { "Check oil level" } },
            null,
            false);

        var result = await service.ExportTasksPdfAsync(snapshot, "My Plans - Line A");

        Assert.True(result.IsSuccess);
        Assert.Equal(pdf, result.Data);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(
            "/api/table/pdf?title=My%20Plans%20-%20Line%20A",
            request.Uri.PathAndQuery);
    }
}
