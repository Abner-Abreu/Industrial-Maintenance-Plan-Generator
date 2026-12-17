using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.PlanAssig;
using IndustrialPlanGenerator.Services.Contracts.PlanExec;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.Reinspection;
using IndustrialPlanGenerator.Services.Contracts.Validations;
using IndustrialPlanGenerator.Web.Client.Components.Table;
using Sut = IndustrialPlanGenerator.Web.Client.Services.LinePlansService.LinePlansService;

namespace IndustrialPlanGenerator.Tests.Web.Client.Services.LinePlans;

/// <summary>
/// Contract tests for <c>LinePlansService</c>: verifies the HTTP routes, query
/// filters, response mapping, traceability composition and error translation used
/// by the Line Plans &amp; Traceability page. A stub <see cref="HttpMessageHandler"/>
/// replaces the network, so the tests run without a server or a browser.
/// </summary>
public sealed class LinePlansServiceTests
{
    private static readonly Guid LineId = Guid.Parse("11111111-1111-4111-8111-111111111111");
    private static readonly Guid LineId2 = Guid.Parse("11111111-1111-4111-8111-111111111112");
    private static readonly Guid SystemId = Guid.Parse("22222222-2222-4222-8222-222222222221");
    private static readonly Guid SystemId2 = Guid.Parse("22222222-2222-4222-8222-222222222222");

    private static readonly Guid PlanId = Guid.Parse("33333333-3333-4333-8333-333333333331");
    private static readonly Guid PlanId2 = Guid.Parse("33333333-3333-4333-8333-333333333332");

    private static readonly Guid TechId = Guid.Parse("44444444-4444-4444-8444-444444444441");
    private static readonly Guid TechId2 = Guid.Parse("44444444-4444-4444-8444-444444444442");

    private static readonly Guid AssignmentId = Guid.Parse("55555555-5555-4555-8555-555555555551");
    private static readonly Guid AssignmentId2 = Guid.Parse("55555555-5555-4555-8555-555555555552");

    private static readonly Guid OperatorId = Guid.Parse("66666666-6666-4666-8666-666666666661");
    private static readonly Guid OperatorId2 = Guid.Parse("66666666-6666-4666-8666-666666666662");

    private static readonly Guid ReviewerId = Guid.Parse("77777777-7777-4777-8777-777777777771");
    private static readonly Guid ReviewerId2 = Guid.Parse("77777777-7777-4777-8777-777777777772");

    private static readonly Guid TaskId = Guid.Parse("88888888-8888-4888-8888-888888888881");
    private static readonly Guid TaskId2 = Guid.Parse("88888888-8888-4888-8888-888888888882");

    private static readonly Guid ExecutionId = Guid.Parse("99999999-9999-4999-8999-999999999991");
    private static readonly Guid ExecutionId2 = Guid.Parse("99999999-9999-4999-8999-999999999992");

    private static readonly Guid ReinspectionId = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1");
    private static readonly Guid ReinspectionId2 = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa2");

    private static readonly Guid ValidationId = Guid.Parse("bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbb1");
    private static readonly Guid ValidationId2 = Guid.Parse("bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbb2");

    private static readonly DateOnly Today = new(2026, 12, 16);

    // Data served by the fake backend.
    private static readonly List<LineSummaryDto> Lines =
    [
        new(LineId, "Packaging line", "Bottling", 2),
        new(LineId2, "Assembly line", "Assembly", 2)
    ];

    private static readonly List<LineDetailDto> LineDetails =
    [
        new(LineId, "Packaging line", "Bottling",
        [
            new(SystemId, "Conveyor", "Main conveyor", "Operational"),
            new(SystemId2, "Packer", "Packaging unit", "Operational")
        ]),
        new(LineId2, "Assembly line", "Assembly",
        [
            new(SystemId, "Conveyor", "Main conveyor", "Operational"),
            new(SystemId2, "Packer", "Packaging unit", "Operational")
        ])
    ];

    private static readonly Dictionary<Guid, string> UserNames = new()
    {
        [TechId] = "Carlos Perez",
        [TechId2] = "Marta Gomez",
        [OperatorId] = "Luis Fernandez",
        [OperatorId2] = "Ana Rodriguez",
        [ReviewerId] = "Pedro Sanchez",
        [ReviewerId2] = "Laura Diaz"
    };

    // ------------------------------ Test infrastructure ------------------------------

    /// <summary>Snapshot of a request. The service disposes the real message, so it is copied on arrival.</summary>
    private sealed record RecordedRequest(
        HttpMethod Method, Uri Uri, string? ContentType, string? Body);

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
    /// Fake backend that answers every endpoint the service uses. Each optional
    /// argument overrides the default response for that endpoint.
    /// </summary>
    private static StubHandler Backend(
        IReadOnlyList<LineSummaryDto>? lines = null,
        IReadOnlyList<LineDetailDto>? lineDetails = null,
        IReadOnlyList<PlanDto>? plans = null,
        IReadOnlyList<PlanViewDto>? planViews = null,
        IReadOnlyList<AssignationDto>? assignments = null,
        IReadOnlyDictionary<Guid, List<PlanExecutionsDto>>? executions = null,
        IReadOnlyList<ReinspectionDto>? reinspections = null,
        IReadOnlyList<ValidationDto>? validations = null) =>
        Respond(request => BackendResponse(
            request, lines, lineDetails, plans, planViews, assignments, executions, reinspections, validations));

    private static HttpResponseMessage BackendResponse(
        HttpRequestMessage request,
        IReadOnlyList<LineSummaryDto>? lines,
        IReadOnlyList<LineDetailDto>? lineDetails,
        IReadOnlyList<PlanDto>? plans,
        IReadOnlyList<PlanViewDto>? planViews,
        IReadOnlyList<AssignationDto>? assignments,
        IReadOnlyDictionary<Guid, List<PlanExecutionsDto>>? executions,
        IReadOnlyList<ReinspectionDto>? reinspections,
        IReadOnlyList<ValidationDto>? validations)
    {
        var path = request.RequestUri!.AbsolutePath;

        if (path == "/api/lines")
        {
            return Json(lines ?? Lines);
        }

        if (path.StartsWith("/api/lines/", StringComparison.Ordinal))
        {
            var id = Guid.Parse(path["/api/lines/".Length..]);
            var detail = (lineDetails ?? LineDetails).FirstOrDefault(line => line.Id == id);
            return detail is null ? Status(HttpStatusCode.NotFound) : Json(detail);
        }

        if (path == "/api/planes")
        {
            return Json(plans ?? new List<PlanDto>());
        }

        if (path.StartsWith("/api/planes/", StringComparison.Ordinal))
        {
            var id = Guid.Parse(path["/api/planes/".Length..]);
            var view = (planViews ?? []).FirstOrDefault(candidate => candidate.Plan.id == id);
            return view is null ? Status(HttpStatusCode.NotFound) : Json(view);
        }

        if (path == "/api/asignaciones")
        {
            return Json(assignments ?? new List<AssignationDto>());
        }

        if (path.StartsWith("/api/asignaciones/", StringComparison.Ordinal))
        {
            var id = Guid.Parse(path["/api/asignaciones/".Length..]);
            return Json(executions is not null && executions.TryGetValue(id, out var list)
                ? list
                : new List<PlanExecutionsDto>());
        }

        if (path == "/api/reinspecciones")
        {
            return Json(reinspections ?? new List<ReinspectionDto>());
        }

        if (path == "/api/validaciones")
        {
            return Json(validations ?? new List<ValidationDto>());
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

    private static Sut CreateService(StubHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") });

    private static int CountRequests(StubHandler handler, string path) =>
        handler.Requests.Count(request => request.Uri.AbsolutePath == path);

    // ------------------------------ Test data ------------------------------

    private static PlanParametersDto Parameters() => new(0.5, 0.3, 0.2, 12, 0.9);

    private static PlanDto Plan(
        Guid? id = null,
        Guid? lineId = null,
        Guid? techId = null,
        DateOnly? creationDate = null,
        PlanStatus status = PlanStatus.Generated,
        bool allCriteriaMet = true,
        PlanParametersDto? parameters = null,
        string? creatorName = null) =>
        new(
            id ?? PlanId,
            lineId ?? LineId,
            techId ?? TechId,
            creationDate ?? Today,
            status,
            allCriteriaMet,
            parameters,
            creatorName);

    private static PlanViewDto PlanView(
        PlanDto? plan = null,
        PlanParametersDto? parameters = null,
        List<PlanTasksinOrderDto>? tasks = null,
        PlanValidDto? validation = null) =>
        new(plan ?? Plan(), parameters, tasks ?? [], validation);

    private static PlanTasksinOrderDto PlanTask(
        int order,
        Guid taskId,
        string description,
        MaintenanceType type = MaintenanceType.Preventive,
        Criticality criticality = Criticality.High,
        Guid? systemId = null) =>
        new(order, new PlanTaskDto(taskId, description, type, criticality, systemId ?? SystemId));

    private static AssignationDto Assignment(
        Guid id, Guid planId, Guid operatorId, DateOnly? date = null) =>
        new(id, planId, operatorId, date ?? Today);

    private static PlanExecutionsDto Execution(
        Guid id,
        Guid taskId,
        string description,
        bool compliance,
        string? comments = null,
        DateOnly? date = null) =>
        new(
            id,
            new ExecTaskDto(taskId, description, Criticality.High, SystemId),
            compliance,
            comments,
            date ?? Today);

    private static ReinspectionDto Reinspection(
        Guid id,
        Guid executionId,
        Guid taskId,
        Guid? techId = null,
        ReinspectionStatus status = ReinspectionStatus.Pending,
        string? manualResult = null,
        DateOnly? date = null,
        DateOnly? resultDate = null) =>
        new(
            id,
            new ReinspectionExecDto(executionId, taskId, "Needs another look"),
            techId,
            date ?? Today,
            status,
            manualResult,
            resultDate);

    private static ValidationDto Validation(
        Guid id,
        Guid planId,
        Guid reviewerId,
        DateOnly date,
        string comments,
        ValidationResult result) =>
        new(id, planId, reviewerId, date, comments, result);

    // ------------------------------ GetLinePlansAsync (LIN-1, PLN-3) ------------------------------

    [Fact]
    public async Task GetLinePlansAsync_NoLineId_SelectsFirstLineAndReturnsItsPlans()
    {
        var plan = Plan(parameters: Parameters(), creatorName: "Carlos Perez");
        var handler = Backend(plans: [plan]);

        var result = await CreateService(handler).GetLinePlansAsync();

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal(Lines, result.Data.Lines);
        Assert.Equal(LineId, result.Data.SelectedLineId);

        var item = Assert.Single(result.Data.Plans);
        Assert.Equal(plan.id, item.Id);
        Assert.Equal(LineId, item.LineId);
        Assert.Equal(TechId, item.CreatorId);
        Assert.Equal("Carlos Perez", item.CreatorName);
        Assert.Equal(Today, item.CreationDate);
        Assert.Equal(PlanStatus.Generated, item.Status);
        Assert.True(item.AllCriteriaMet);
        Assert.Equal(Parameters(), item.Parameters);

        Assert.Contains(handler.Requests, request => request.Uri.PathAndQuery == "/api/lines");
        Assert.Contains(
            handler.Requests,
            request => request.Uri.PathAndQuery == $"/api/planes?lineId={LineId}");
        Assert.DoesNotContain(
            handler.Requests,
            request => request.Uri.AbsolutePath.StartsWith("/api/users/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GetLinePlansAsync_WithLineId_UsesTheRequestedLine()
    {
        var handler = Backend(plans: [Plan(lineId: LineId2)]);

        var result = await CreateService(handler).GetLinePlansAsync(LineId2);

        Assert.True(result.IsSuccess);
        Assert.Equal(LineId2, result.Data!.SelectedLineId);
        Assert.Contains(
            handler.Requests,
            request => request.Uri.PathAndQuery == $"/api/planes?lineId={LineId2}");
    }

    [Fact]
    public async Task GetLinePlansAsync_NoVisibleLines_ReturnsNoSelectionWithoutAskingPlans()
    {
        var handler = Backend(lines: []);

        var result = await CreateService(handler).GetLinePlansAsync();

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Empty(result.Data.Lines);
        Assert.Null(result.Data.SelectedLineId);
        Assert.Empty(result.Data.Plans);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task GetLinePlansAsync_MissingCreatorName_ResolvesTheUserOncePerId()
    {
        var handler = Backend(
            plans:
            [
                Plan(id: PlanId, creatorName: null),
                Plan(id: PlanId2, creatorName: null)
            ]);

        var result = await CreateService(handler).GetLinePlansAsync();

        Assert.True(result.IsSuccess);
        Assert.All(result.Data!.Plans, item => Assert.Equal("Carlos Perez", item.CreatorName));
        Assert.Equal(1, CountRequests(handler, $"/api/users/{TechId}"));
    }

    [Fact]
    public async Task GetLinePlansAsync_UnknownCreator_UsesTheShortIdFallback()
    {
        var unknownTech = Guid.NewGuid();
        var handler = Backend(plans: [Plan(techId: unknownTech, creatorName: null)]);

        var result = await CreateService(handler).GetLinePlansAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(
            $"User {unknownTech.ToString()[..8]}",
            Assert.Single(result.Data!.Plans).CreatorName);
    }

    [Fact]
    public async Task GetLinePlansAsync_EmptyOrNullBodies_AreTreatedAsEmptyLists()
    {
        var handler = Respond(request => request.RequestUri!.AbsolutePath switch
        {
            "/api/lines" => Raw("null"),
            "/api/planes" => Raw(""),
            _ => Status(HttpStatusCode.NotFound)
        });

        var result = await CreateService(handler).GetLinePlansAsync(LineId);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Empty(result.Data.Lines);
        Assert.Empty(result.Data.Plans);
        Assert.Equal(LineId, result.Data.SelectedLineId);
    }

    [Fact]
    public async Task GetLinePlansAsync_ReadsPlanStatusSentAsText()
    {
        var body = $$"""
            [{"id":"{{PlanId}}","lineId":"{{LineId}}","techId":"{{TechId}}","creationDate":"2026-12-16",
              "status":"Validated","allCriteriaMet":true,"planParameters":null,"creatorName":"Carlos Perez"}]
            """;
        var handler = Respond(request => request.RequestUri!.AbsolutePath == "/api/planes"
            ? Raw(body)
            : Json(Lines));

        var result = await CreateService(handler).GetLinePlansAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(PlanStatus.Validated, Assert.Single(result.Data!.Plans).Status);
    }

    [Fact]
    public async Task GetLinePlansAsync_LinesFailure_ReturnsTheProblemDetail()
    {
        var handler = Respond(_ => Raw(
            """{"detail":"Lines could not be loaded."}""", HttpStatusCode.InternalServerError));

        var result = await CreateService(handler).GetLinePlansAsync();

        Assert.False(result.IsSuccess);
        Assert.Null(result.Data);
        Assert.Equal("Lines could not be loaded.", result.ErrorMessage);
    }

    [Fact]
    public async Task GetLinePlansAsync_PlansFailure_ReturnsTheProblemDetail()
    {
        var handler = Respond(request => request.RequestUri!.AbsolutePath == "/api/lines"
            ? Json(Lines)
            : Raw("""{"detail":"Plans could not be loaded."}""", HttpStatusCode.InternalServerError));

        var result = await CreateService(handler).GetLinePlansAsync();

        Assert.False(result.IsSuccess);
        Assert.Null(result.Data);
        Assert.Equal("Plans could not be loaded.", result.ErrorMessage);
    }

    [Fact]
    public async Task GetLinePlansAsync_NetworkFailure_ReturnsFailure()
    {
        var handler = new StubHandler((_, _) => throw new HttpRequestException("Network unavailable."));

        var result = await CreateService(handler).GetLinePlansAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal("Network unavailable.", result.ErrorMessage);
    }

    // ------------------------------ GetPlanDetailAsync (PLN-4) ------------------------------

    [Fact]
    public async Task GetPlanDetailAsync_MapsThePlanTasksAndResolvedNames()
    {
        var parameters = Parameters();
        var tasks = new List<PlanTasksinOrderDto>
        {
            PlanTask(2, TaskId2, "Calibrate sensor", MaintenanceType.Predictive, Criticality.Medium, SystemId2),
            PlanTask(1, TaskId, "Inspect conveyor", MaintenanceType.Preventive, Criticality.High, SystemId)
        };
        var view = PlanView(Plan(creatorName: null), parameters, tasks);
        var handler = Backend(planViews: [view]);

        var result = await CreateService(handler).GetPlanDetailAsync(PlanId);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        var detail = result.Data;
        Assert.Equal(PlanId, detail.PlanId);
        Assert.Equal(LineId, detail.LineId);
        Assert.Equal("Packaging line", detail.LineName);
        Assert.Equal(TechId, detail.CreatorId);
        Assert.Equal("Carlos Perez", detail.CreatorName);
        Assert.Equal(Today, detail.CreationDate);
        Assert.Equal(PlanStatus.Generated, detail.Status);
        Assert.True(detail.AllCriteriaMet);
        Assert.Equal(parameters, detail.Parameters);
        Assert.Equal([1, 2], detail.Tasks.Select(task => task.Order));
        Assert.Equal(["Inspect conveyor", "Calibrate sensor"], detail.Tasks.Select(task => task.Description));
        Assert.Equal(["Conveyor", "Packer"], detail.Tasks.Select(task => task.SystemName));
        Assert.Equal(MaintenanceType.Predictive, detail.Tasks[1].Type);
        Assert.Equal(Criticality.Medium, detail.Tasks[1].Criticality);

        Assert.Equal(1, CountRequests(handler, $"/api/planes/{PlanId}"));
        Assert.Equal(1, CountRequests(handler, $"/api/lines/{LineId}"));
        Assert.Equal(1, CountRequests(handler, $"/api/users/{TechId}"));
    }

    [Fact]
    public async Task GetPlanDetailAsync_DetailWithoutParameters_FallsBackToThePlanParameters()
    {
        var parameters = Parameters();
        var view = PlanView(Plan(parameters: parameters, creatorName: "Carlos Perez"), parameters: null);
        var handler = Backend(planViews: [view]);

        var result = await CreateService(handler).GetPlanDetailAsync(PlanId);

        Assert.True(result.IsSuccess);
        Assert.Equal(parameters, result.Data!.Parameters);
        Assert.DoesNotContain(
            handler.Requests,
            request => request.Uri.AbsolutePath.StartsWith("/api/users/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GetPlanDetailAsync_LookupFailures_UseTheShortIdFallbacks()
    {
        var view = PlanView(Plan(creatorName: null), tasks: [PlanTask(1, TaskId, "Inspect conveyor")]);
        var handler = Respond(request => request.RequestUri!.AbsolutePath == $"/api/planes/{PlanId}"
            ? Json(view)
            : Status(HttpStatusCode.NotFound));

        var result = await CreateService(handler).GetPlanDetailAsync(PlanId);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal($"Line {LineId.ToString()[..8]}", result.Data.LineName);
        Assert.Equal($"User {TechId.ToString()[..8]}", result.Data.CreatorName);
        Assert.Equal($"System {SystemId.ToString()[..8]}", Assert.Single(result.Data.Tasks).SystemName);
    }

    [Fact]
    public async Task GetPlanDetailAsync_NotFound_ReturnsTheProblemDetail()
    {
        var handler = Respond(_ => Raw(
            """{"title":"Plan not found."}""", HttpStatusCode.NotFound));

        var result = await CreateService(handler).GetPlanDetailAsync(PlanId);

        Assert.False(result.IsSuccess);
        Assert.Equal("Plan not found.", result.ErrorMessage);
    }

    [Fact]
    public async Task GetPlanDetailAsync_EmptyBody_ReturnsFailure()
    {
        var handler = Respond(_ => Raw(""));

        var result = await CreateService(handler).GetPlanDetailAsync(PlanId);

        Assert.False(result.IsSuccess);
        Assert.Equal("The plan could not be read.", result.ErrorMessage);
    }

    // ------------------------------ GetPlanTraceabilityAsync (RF-29) ------------------------------

    [Fact]
    public async Task GetPlanTraceabilityAsync_BuildsTheCompleteChainAndResolvesEveryName()
    {
        var tasks = new List<PlanTasksinOrderDto>
        {
            PlanTask(1, TaskId, "Inspect conveyor", systemId: SystemId),
            PlanTask(2, TaskId2, "Replace belt", MaintenanceType.Corrective, Criticality.Medium, SystemId2)
        };
        var view = PlanView(
            Plan(status: PlanStatus.Validated, creatorName: null),
            Parameters(),
            tasks);

        var assignment1 = Assignment(AssignmentId, PlanId, OperatorId, Today.AddDays(1));
        var assignment2 = Assignment(AssignmentId2, PlanId, OperatorId2, Today.AddDays(2));

        var executions = new Dictionary<Guid, List<PlanExecutionsDto>>
        {
            [AssignmentId] =
            [
                Execution(ExecutionId, TaskId, "Inspect conveyor", false, "Belt misaligned", Today.AddDays(3)),
                Execution(ExecutionId2, TaskId2, "Replace belt", true, date: Today.AddDays(4))
            ],
            [AssignmentId2] = []
        };

        var unrelatedExecutionId = Guid.NewGuid();
        var reinspections = new List<ReinspectionDto>
        {
            Reinspection(
                ReinspectionId, ExecutionId, TaskId, TechId2,
                ReinspectionStatus.Completed, "Adjusted", Today.AddDays(5), Today.AddDays(6)),
            Reinspection(
                ReinspectionId2, unrelatedExecutionId, TaskId, TechId2,
                ReinspectionStatus.Pending, date: Today.AddDays(5))
        };

        var validations = new List<ValidationDto>
        {
            Validation(ValidationId, PlanId, ReviewerId, Today.AddDays(7), "Initial review", ValidationResult.Rejected),
            Validation(ValidationId2, PlanId, ReviewerId2, Today.AddDays(8), "Approved after fixes", ValidationResult.Approved),
            Validation(Guid.NewGuid(), PlanId2, ReviewerId, Today.AddDays(9), "Other plan", ValidationResult.Approved)
        };

        var handler = Backend(
            planViews: [view],
            assignments: [assignment1, assignment2],
            executions: executions,
            reinspections: reinspections,
            validations: validations);

        var result = await CreateService(handler).GetPlanTraceabilityAsync(PlanId);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal("Packaging line", result.Data.LineName);
        Assert.Equal(4, result.Data.Rows.Count);

        var first = result.Data.Rows[0];
        Assert.Equal(1, first.Task.Order);
        Assert.Equal("Inspect conveyor", first.Task.Description);
        Assert.Equal("Conveyor", first.Task.SystemName);
        Assert.Equal(PlanId, first.Plan.Id);
        Assert.Equal("Carlos Perez", first.Plan.CreatorName);
        Assert.Equal(PlanStatus.Validated, first.Plan.Status);
        Assert.Equal(AssignmentId, first.Assignment!.Id);
        Assert.Equal("Luis Fernandez", first.Assignment.OperatorName);
        Assert.Equal(ExecutionId, first.Execution!.Id);
        Assert.False(first.Execution.Compliance);
        Assert.Equal("Belt misaligned", first.Execution.Comments);
        Assert.Equal(ReinspectionId, first.Reinspection!.Id);
        Assert.Equal(ReinspectionStatus.Completed, first.Reinspection.Status);
        Assert.Equal("Marta Gomez", first.Reinspection.SupportTechnicianName);
        Assert.Equal("Adjusted", first.Reinspection.ManualResult);
        Assert.Equal(Today.AddDays(6), first.Reinspection.ResultDate);
        Assert.Equal(ValidationId2, first.Validation!.Id);
        Assert.Equal(ValidationResult.Approved, first.Validation.Result);
        Assert.Equal("Laura Diaz", first.Validation.ReviewerName);

        var second = result.Data.Rows[1];
        Assert.Equal(1, second.Task.Order);
        Assert.Equal(AssignmentId2, second.Assignment!.Id);
        Assert.Null(second.Execution);
        Assert.Null(second.Reinspection);

        var third = result.Data.Rows[2];
        Assert.Equal(2, third.Task.Order);
        Assert.Equal("Packer", third.Task.SystemName);
        Assert.Equal(AssignmentId, third.Assignment!.Id);
        Assert.Equal(ExecutionId2, third.Execution!.Id);
        Assert.True(third.Execution.Compliance);
        Assert.Null(third.Reinspection);

        var fourth = result.Data.Rows[3];
        Assert.Equal(2, fourth.Task.Order);
        Assert.Equal(AssignmentId2, fourth.Assignment!.Id);
        Assert.Null(fourth.Execution);

        // The unrelated reinspection and the validation of another plan are excluded.
        Assert.DoesNotContain(result.Data.Rows, row => row.Reinspection?.Id == ReinspectionId2);
        Assert.All(result.Data.Rows, row => Assert.Equal(ValidationId2, row.Validation!.Id));

        // Each endpoint is queried once and each user is resolved once.
        Assert.Equal(1, CountRequests(handler, $"/api/planes/{PlanId}"));
        Assert.Equal(1, CountRequests(handler, "/api/asignaciones"));
        Assert.Equal(1, CountRequests(handler, "/api/reinspecciones"));
        Assert.Equal(1, CountRequests(handler, "/api/validaciones"));
        Assert.Equal(1, CountRequests(handler, $"/api/asignaciones/{AssignmentId}"));
        Assert.Equal(1, CountRequests(handler, $"/api/asignaciones/{AssignmentId2}"));
        Assert.Equal(1, CountRequests(handler, $"/api/lines/{LineId}"));
        Assert.Equal(1, CountRequests(handler, $"/api/users/{TechId}"));
        Assert.Equal(1, CountRequests(handler, $"/api/users/{OperatorId}"));
        Assert.Equal(1, CountRequests(handler, $"/api/users/{OperatorId2}"));
        Assert.Equal(1, CountRequests(handler, $"/api/users/{TechId2}"));
        Assert.Equal(1, CountRequests(handler, $"/api/users/{ReviewerId2}"));
        Assert.Equal(0, CountRequests(handler, $"/api/users/{ReviewerId}"));
    }

    [Fact]
    public async Task GetPlanTraceabilityAsync_NoAssignments_KeepsOneRowPerTask()
    {
        var view = PlanView(tasks:
        [
            PlanTask(1, TaskId, "Inspect conveyor"),
            PlanTask(2, TaskId2, "Replace belt")
        ]);
        var validation = Validation(
            ValidationId, PlanId, ReviewerId, Today, "Approved", ValidationResult.Approved);
        var handler = Backend(planViews: [view], validations: [validation]);

        var result = await CreateService(handler).GetPlanTraceabilityAsync(PlanId);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Data!.Rows.Count);
        Assert.All(result.Data.Rows, row =>
        {
            Assert.Null(row.Assignment);
            Assert.Null(row.Execution);
            Assert.Null(row.Reinspection);
            Assert.Equal(ValidationId, row.Validation!.Id);
        });
        Assert.Equal([TaskId, TaskId2], result.Data.Rows.Select(row => row.Task.TaskId));
    }

    [Fact]
    public async Task GetPlanTraceabilityAsync_SeveralReinspections_ProduceOneRowEach()
    {
        var view = PlanView(tasks: [PlanTask(1, TaskId, "Inspect conveyor")]);
        var handler = Backend(
            planViews: [view],
            assignments: [Assignment(AssignmentId, PlanId, OperatorId)],
            executions: new Dictionary<Guid, List<PlanExecutionsDto>>
            {
                [AssignmentId] = [Execution(ExecutionId, TaskId, "Inspect conveyor", false)]
            },
            reinspections:
            [
                Reinspection(ReinspectionId, ExecutionId, TaskId),
                Reinspection(ReinspectionId2, ExecutionId, TaskId, TechId2, ReinspectionStatus.Completed)
            ]);

        var result = await CreateService(handler).GetPlanTraceabilityAsync(PlanId);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Data!.Rows.Count);
        Assert.All(result.Data.Rows, row => Assert.Equal(ExecutionId, row.Execution!.Id));
        Assert.Equal(
            [ReinspectionId, ReinspectionId2],
            result.Data.Rows.Select(row => row.Reinspection!.Id));
    }

    [Fact]
    public async Task GetPlanTraceabilityAsync_EmptyOrNullCoreBodies_AreTreatedAsEmptyLists()
    {
        var view = PlanView(tasks: [PlanTask(1, TaskId, "Inspect conveyor")]);
        var handler = Respond(request =>
        {
            var path = request.RequestUri!.AbsolutePath;

            if (path == $"/api/planes/{PlanId}")
            {
                return Json(view);
            }

            if (path == "/api/asignaciones")
            {
                return Raw("");
            }

            if (path == "/api/reinspecciones")
            {
                return Raw("null");
            }

            if (path == "/api/validaciones")
            {
                return Raw("[]");
            }

            if (path.StartsWith("/api/lines/", StringComparison.Ordinal))
            {
                return Json(LineDetails[0]);
            }

            if (path.StartsWith("/api/users/", StringComparison.Ordinal))
            {
                return Raw("""{"id":"44444444-4444-4444-8444-444444444441","name":"Carlos Perez"}""");
            }

            return Status(HttpStatusCode.NotFound);
        });

        var result = await CreateService(handler).GetPlanTraceabilityAsync(PlanId);

        Assert.True(result.IsSuccess);
        var row = Assert.Single(result.Data!.Rows);
        Assert.Null(row.Assignment);
        Assert.Null(row.Execution);
        Assert.Null(row.Reinspection);
        Assert.Null(row.Validation);
    }

    public static TheoryData<string> TraceabilityFailures => new()
    {
        $"/api/planes/{PlanId}",
        "/api/asignaciones",
        "/api/reinspecciones",
        "/api/validaciones",
        $"/api/asignaciones/{AssignmentId}"
    };

    [Theory]
    [MemberData(nameof(TraceabilityFailures))]
    public async Task GetPlanTraceabilityAsync_CoreEndpointFailure_ReturnsTheProblemDetail(string failingPath)
    {
        var handler = Respond(request =>
        {
            if (request.RequestUri!.AbsolutePath == failingPath)
            {
                return Raw(
                    """{"detail":"Traceability could not be loaded."}""",
                    HttpStatusCode.InternalServerError);
            }

            return BackendResponse(
                request,
                Lines,
                LineDetails,
                plans: null,
                planViews: [PlanView(tasks: [PlanTask(1, TaskId, "Inspect conveyor")])],
                assignments: [Assignment(AssignmentId, PlanId, OperatorId)],
                executions: new Dictionary<Guid, List<PlanExecutionsDto>>(),
                reinspections: [],
                validations: []);
        });

        var result = await CreateService(handler).GetPlanTraceabilityAsync(PlanId);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Data);
        Assert.Equal("Traceability could not be loaded.", result.ErrorMessage);
    }

    [Fact]
    public async Task GetPlanTraceabilityAsync_LookupFailures_UseTheShortIdFallbacks()
    {
        var view = PlanView(
            Plan(creatorName: null),
            tasks: [PlanTask(1, TaskId, "Inspect conveyor")]);
        var handler = Respond(request => request.RequestUri!.AbsolutePath == $"/api/planes/{PlanId}"
            ? Json(view)
            : request.RequestUri!.AbsolutePath == "/api/asignaciones"
                ? Json(new List<AssignationDto>())
                : request.RequestUri!.AbsolutePath == "/api/reinspecciones"
                    ? Json(new List<ReinspectionDto>())
                    : request.RequestUri!.AbsolutePath == "/api/validaciones"
                        ? Json(new List<ValidationDto>())
                        : Status(HttpStatusCode.NotFound));

        var result = await CreateService(handler).GetPlanTraceabilityAsync(PlanId);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal($"Line {LineId.ToString()[..8]}", result.Data.LineName);
        var row = Assert.Single(result.Data.Rows);
        Assert.Equal($"User {TechId.ToString()[..8]}", row.Plan.CreatorName);
        Assert.Equal($"System {SystemId.ToString()[..8]}", row.Task.SystemName);
    }

    // ------------------------------ ExportTablePdfAsync (RF-23) ------------------------------

    [Fact]
    public async Task ExportTablePdfAsync_PostsTheSnapshotAndTitle_AndReturnsThePdfBytes()
    {
        var snapshot = new TableSnapshot(
            new List<string> { "Task", "Plan" },
            new List<IReadOnlyList<string>>
            {
                new List<string> { "Inspect conveyor", "2026-12-16" }
            },
            SortColumn: 0,
            Descending: true);
        var pdf = Encoding.UTF8.GetBytes("%PDF-1.4 demo");
        var handler = Respond(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(pdf)
        });

        var result = await CreateService(handler).ExportTablePdfAsync(
            snapshot, "Line Plans - Traceability");

        Assert.True(result.IsSuccess);
        Assert.Equal(pdf, result.Data);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(
            "/api/table/pdf?title=Line%20Plans%20-%20Traceability",
            request.Uri.PathAndQuery);
        Assert.Equal("application/json", request.ContentType);

        using var body = JsonDocument.Parse(request.Body!);
        Assert.Equal("Task", body.RootElement.GetProperty("headers")[0].GetString());
        Assert.Equal("Inspect conveyor", body.RootElement.GetProperty("rows")[0][0].GetString());
        Assert.Equal(0, body.RootElement.GetProperty("sortColumn").GetInt32());
        Assert.True(body.RootElement.GetProperty("descending").GetBoolean());
    }

    [Fact]
    public async Task ExportTablePdfAsync_OnApiFailure_ReturnsTheProblemDetail()
    {
        var snapshot = new TableSnapshot(
            new List<string> { "Task" },
            new List<IReadOnlyList<string>> { new List<string> { "Inspect conveyor" } },
            null,
            false);
        var handler = Respond(_ => Raw(
            """{"detail":"PDF generation failed."}""", HttpStatusCode.InternalServerError));

        var result = await CreateService(handler).ExportTablePdfAsync(snapshot, "Traceability");

        Assert.False(result.IsSuccess);
        Assert.Null(result.Data);
        Assert.Equal("PDF generation failed.", result.ErrorMessage);
    }

    [Fact]
    public async Task ExportTablePdfAsync_NullSnapshot_ThrowsArgumentNull()
    {
        var handler = Respond(_ => Status(HttpStatusCode.OK));

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => CreateService(handler).ExportTablePdfAsync(null!, "Traceability"));

        Assert.Empty(handler.Requests);
    }
}
