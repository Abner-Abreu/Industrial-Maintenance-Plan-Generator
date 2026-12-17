using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using Blazored.LocalStorage;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Catalogs;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Reports;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Services.ReportsService;
using NSubstitute;

namespace IndustrialPlanGenerator.Tests.Web.Client.Services.Reports;

public sealed class ReportsServiceTests
{
    private static readonly Guid LineId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid SystemId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid TaskA = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid TaskB = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid PlanId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid UserId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid OperatorA = Guid.Parse("77777777-7777-7777-7777-777777777777");
    private static readonly Guid OperatorB = Guid.Parse("88888888-8888-8888-8888-888888888888");
    private static readonly Guid ShiftId = Guid.Parse("99999999-9999-9999-9999-999999999999");

    // ------------------------------ Test infrastructure ------------------------------

    private sealed record RecordedRequest(HttpMethod Method, Uri Uri, string? Authorization);

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        private readonly ConcurrentQueue<RecordedRequest> _requests = new();

        public IReadOnlyCollection<RecordedRequest> Requests => _requests;
        public RecordedRequest Single => Assert.Single(_requests);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            _requests.Enqueue(new RecordedRequest(
                request.Method, request.RequestUri!, request.Headers.Authorization?.ToString()));

            return Task.FromResult(respond(request));
        }
    }

    private static HttpResponseMessage Json<T>(T value) =>
        new(HttpStatusCode.OK) { Content = JsonContent.Create(value) };

    private static HttpResponseMessage Raw(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static HttpResponseMessage Status(HttpStatusCode status) => new(status);

    /// <summary>Answers by path. An unexpected path gets a 500 so the test fails loudly.</summary>
    private static StubHandler Routes(params (string Path, Func<HttpResponseMessage> Response)[] routes) =>
        new(request =>
        {
            var match = routes.FirstOrDefault(r => r.Path == request.RequestUri!.AbsolutePath);
            return match.Response?.Invoke() ?? Status(HttpStatusCode.InternalServerError);
        });

    private static ReportsService CreateService(StubHandler handler, string? token = "jwt-token")
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") };

        var storage = Substitute.For<ILocalStorageService>();
        storage.GetItemAsStringAsync("authToken", Arg.Any<CancellationToken>())
            .Returns(new ValueTask<string?>(token));

        return new ReportsService(http, storage);
    }

    private static (string, Func<HttpResponseMessage>) Lines() =>
        ("/api/lines", () => Json(new List<LineSummaryDto> { new(LineId, "Line A", "Bottling", 1) }));

    private static (string, Func<HttpResponseMessage>) User(Guid id, string name) =>
        ($"/api/users/{id}", () => Json(new UserDetailDto(id, name, "Technician", null, null, null, null, [])));

    private static (string, Func<HttpResponseMessage>) Operators() =>
        ($"/api/lines/{LineId}/operators",
            () => Json(new List<LineOperatorDto> { new(OperatorA, "Ana", 30), new(OperatorB, "Luis", 40) }));

    private static ReportPlanParametersDto Plan(Guid id) =>
        new(new ReportPlanDto(id, UserId, new DateOnly(2026, 10, 5)), new ReportParametersDto(0.5, 0.3, 0.2));

    private static ReportTasksDto Task_(Guid id, Criticality criticality = Criticality.High) =>
        new(id, $"Task {id}", criticality, SystemId);

    private static ReportOperatorPerformanceDto Performance(Guid operatorId, params bool[] results) =>
        new(operatorId, results.Select(r => new ReportPerformanceDto(TaskA, Criticality.High, r)).ToList());

    private static ReportPlanCompDto Comparison() =>
        new([new ReportDistribDto(SystemId, "Pump", Criticality.High)], true);

    // ------------------------------ Lines and plans ------------------------------

    [Fact]
    public async Task LoadLinesAsync_CallsLinesEndpoint()
    {
        var handler = Routes(Lines());

        var result = await CreateService(handler).LoadLinesAsync();

        Assert.Equal("/api/lines", handler.Single.Uri.AbsolutePath);
        Assert.Equal("Line A", Assert.Single(result).Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    public async Task LoadLinesAsync_EmptyOrNullBody_ReturnsEmptyList(string body)
    {
        var handler = Routes(("/api/lines", () => Raw(body)));

        Assert.Empty(await CreateService(handler).LoadLinesAsync());
    }

    [Fact]
    public async Task LoadLinePlansAsync_AddsCreatorNameAndRequestsEachUserOnce()
    {
        var handler = Routes(
            ("/api/reportes/planes-generados", () => Json(new[] { Plan(PlanId), Plan(Guid.NewGuid()) })),
            User(UserId, "Laura"));

        var result = await CreateService(handler).LoadLinePlansAsync(LineId);

        Assert.All(result, p => Assert.Equal("Laura", p.CreatorName));
        Assert.Single(handler.Requests, r => r.Uri.AbsolutePath == $"/api/users/{UserId}");
        Assert.Contains(handler.Requests, r => r.Uri.Query == $"?lineaId={LineId}");
    }

    [Fact]
    public async Task LoadLinePlansAsync_DeletedCreator_UsesPlaceholderName()
    {
        var handler = Routes(
            ("/api/reportes/planes-generados", () => Json(new[] { Plan(PlanId) })),
            ($"/api/users/{UserId}", () => Status(HttpStatusCode.NotFound)));

        var result = await CreateService(handler).LoadLinePlansAsync(LineId);

        Assert.Equal("Usuario no disponible", Assert.Single(result).CreatorName);
    }

    // ------------------------------ Most executed tasks ------------------------------

    [Fact]
    public async Task LoadMostExecutedTasksAsync_CountsRowsAndOrdersByCount()
    {
        var handler = Routes(
            ("/api/reportes/tareas-mas-ejecutadas", () => Json(new[] { Task_(TaskA), Task_(TaskB), Task_(TaskB) })),
            ($"/api/lines/{LineId}/systems",
                () => Json(new List<EquipmentSystemDto> { new(SystemId, "Pump", "Main", "Operational") })));

        var result = await CreateService(handler).LoadMostExecutedTasksAsync(LineId, top: 5);

        Assert.Equal([TaskB, TaskA], result.Select(t => t.TaskId));
        Assert.Equal([2, 1], result.Select(t => t.Executions));
        Assert.All(result, t => Assert.Equal("Pump", t.SystemName));
        Assert.Contains(handler.Requests, r => r.Uri.Query == $"?lineaId={LineId}&top=5");
    }

    // ------------------------------ Operator performance ------------------------------

    [Fact]
    public async Task LoadOperatorPerformanceAsync_MergesRowsOfTheSameOperator()
    {
        var handler = Routes(
            ("/api/reportes/desempeno-operarios",
                () => Json(new[] { Performance(OperatorA, true), Performance(OperatorA, false) })),
            Operators());

        var result = await CreateService(handler).LoadOperatorPerformanceAsync(LineId, PlanId);

        var item = Assert.Single(result);
        Assert.Equal("Ana", item.OperatorName);
        Assert.Equal(2, item.Total.Executions);
        Assert.Equal(0.5, item.Total.Rate);
        Assert.Equal(3, item.ByCriticality.Count);
        Assert.Null(item.ByCriticality.Single(c => c.Criticality == Criticality.Low).Compliance.Rate);
    }

    // ------------------------------ Plan comparison ------------------------------

    [Fact]
    public async Task LoadPlanComparisonAsync_NoLines_SendsNoRequests()
    {
        var handler = Routes();

        Assert.Empty(await CreateService(handler).LoadPlanComparisonAsync([]));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task LoadPlanComparisonAsync_SamePlanCount_MatchesPlansAndNumbersRepeatedLabels()
    {
        var secondPlan = Guid.NewGuid();
        var handler = Routes(
            ("/api/reportes/comparativa-planes",
                () => Json(new[] { new ReportComparativaPlanDto(LineId, [Comparison(), Comparison()]) })),
            ("/api/reportes/planes-generados", () => Json(new[] { Plan(PlanId), Plan(secondPlan) })),
            Lines(),
            User(UserId, "Laura"));

        var result = await CreateService(handler).LoadPlanComparisonAsync([LineId]);

        var plans = Assert.Single(result).Plans;
        Assert.Equal(["Pump", "Pump #2"], plans.Select(p => p.Label));
        Assert.Equal([PlanId, secondPlan], plans.Select(p => p.PlanId!.Value));
    }

    [Fact]
    public async Task LoadPlanComparisonAsync_DifferentPlanCount_LeavesPlanDataNull()
    {
        var handler = Routes(
            ("/api/reportes/comparativa-planes",
                () => Json(new[] { new ReportComparativaPlanDto(LineId, [Comparison(), Comparison()]) })),
            ("/api/reportes/planes-generados", () => Json(new[] { Plan(PlanId) })),
            Lines());

        var result = await CreateService(handler).LoadPlanComparisonAsync([LineId]);

        Assert.All(Assert.Single(result).Plans, p =>
        {
            Assert.Null(p.PlanId);
            Assert.Null(p.CreationDate);
            Assert.Null(p.CreatorName);
        });
    }

    // ------------------------------ Correlation and non-compliance ------------------------------

    [Fact]
    public async Task LoadCriticalityCorrelationAsync_ReturnsTheThreeLevels()
    {
        var rows = new[]
        {
            new ReportLineAvgPerfDto(Criticality.High,
            [
                new(Task_(TaskA), true, ""),
                new(Task_(TaskA), false, "")
            ])
        };
        var handler = Routes(("/api/reportes/correlacion-criticidad", () => Json(rows)), Lines());

        var result = await CreateService(handler).LoadCriticalityCorrelationAsync([LineId]);

        var levels = Assert.Single(result).Levels;
        Assert.Equal([Criticality.Low, Criticality.Medium, Criticality.High], levels.Select(l => l.Criticality));
        Assert.Equal(0.5, levels[2].Compliance.Rate);
        Assert.Null(levels[0].Compliance.Rate);
    }

    [Fact]
    public async Task LoadTopNonComplianceTasksAsync_RanksByRateAndSkipsTasksWithoutFailures()
    {
        var taskC = Guid.NewGuid();
        var rows = new[]
        {
            new ReportLineAvgPerfDto(Criticality.High,
            [
                new(Task_(TaskA), false, ""),
                new(Task_(TaskA), true, ""),
                new(Task_(TaskB), false, ""),
                new(Task_(taskC), true, "")
            ])
        };
        var handler = Routes(
            ("/api/reportes/correlacion-criticidad", () => Json(rows)),
            ("/api/reportes/tareas-incumplidas",
                () => Json(new[] { new ReportNonComplianceTasksDto(LineId, Task_(TaskA), UserId) })),
            Lines(),
            User(UserId, "Laura"));

        var result = await CreateService(handler).LoadTopNonComplianceTasksAsync([LineId]);

        Assert.Equal([TaskB, TaskA], result.Select(t => t.TaskId));
        Assert.Null(result[0].TechnicianName);
        Assert.Equal("Laura", result[1].TechnicianName);
    }

    // ------------------------------ Reinspection ------------------------------

    [Fact]
    public async Task LoadReinspectionComparisonAsync_NoShifts_OnlyCallsTheReport()
    {
        var handler = Routes(("/api/reportes/reinspeccion-vs-turno", () => Raw("[]")));

        Assert.Empty(await CreateService(handler).LoadReinspectionComparisonAsync(LineId));
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task LoadReinspectionComparisonAsync_ComparesRequestersWithShiftAverage()
    {
        var shifts = new[] { new ReportReinspection(ShiftId, new([OperatorA], [OperatorB], 50)) };
        var handler = Routes(
            ("/api/reportes/reinspeccion-vs-turno", () => Json(shifts)),
            ("/api/reportes/planes-generados", () => Json(new[] { Plan(PlanId) })),
            ("/api/reportes/desempeno-operarios",
                () => Json(new[] { Performance(OperatorA, false), Performance(OperatorB, true, true, true) })),
            ("/api/catalogs/shifts",
                () => Json(new List<ShiftDto> { new(ShiftId, "Morning", "06:00-14:00") })),
            Operators());

        var result = await CreateService(handler).LoadReinspectionComparisonAsync(LineId);

        var shift = Assert.Single(result);
        Assert.Equal("Morning", shift.ShiftName);
        Assert.Equal(50, shift.RequestersPercentage);
        Assert.Equal(0.75, shift.ShiftAverage.Rate);
        Assert.Equal(0, Assert.Single(shift.Requesters).Compliance.Rate);
    }

    // ------------------------------ Authentication ------------------------------

    [Fact]
    public async Task Requests_AttachBearerTokenFromStorage()
    {
        var handler = Routes(Lines());

        await CreateService(handler, token: "my-jwt").LoadLinesAsync();

        Assert.Equal("Bearer my-jwt", handler.Single.Authorization);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Requests_WithoutToken_SendNoAuthorizationHeader(string? token)
    {
        var handler = Routes(Lines());

        await CreateService(handler, token).LoadLinesAsync();

        Assert.Null(handler.Single.Authorization);
    }

    // ------------------------------ Error handling ------------------------------

    [Fact]
    public async Task ReportEndpoint_Unauthorized_ThrowsUnauthorizedAccess()
    {
        var handler = new StubHandler(_ => Status(HttpStatusCode.Unauthorized));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => CreateService(handler).LoadLinePlansAsync(LineId));
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ReportEndpoint_OtherError_ThrowsHttpRequestException(HttpStatusCode status)
    {
        var handler = new StubHandler(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).LoadLinePlansAsync(LineId));

        Assert.Equal(status, ex.StatusCode);
    }

    [Fact]
    public async Task LoadLinesAsync_Unauthorized_ThrowsHttpRequestException()
    {
        var handler = new StubHandler(_ => Status(HttpStatusCode.Unauthorized));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => CreateService(handler).LoadLinesAsync());

        Assert.Equal(HttpStatusCode.Unauthorized, ex.StatusCode);
    }

    [Fact]
    public async Task CancelledToken_ThrowsOperationCancelled()
    {
        var handler = Routes(Lines());
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateService(handler).LoadLinesAsync(cts.Token));
    }
}