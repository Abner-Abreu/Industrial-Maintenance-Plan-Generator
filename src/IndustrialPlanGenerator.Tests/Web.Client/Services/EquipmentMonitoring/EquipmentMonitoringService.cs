using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Web;
using Blazored.LocalStorage;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.EquipmentStatus;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Sensors;
using IndustrialPlanGenerator.Services.Contracts.Telemetry;
using IndustrialPlanGenerator.Web.Client.Services.EquipmentMonitoringService;
using NSubstitute;

namespace IndustrialPlanGenerator.Tests.Web.Client.Services.EquipmentMonitoring;

public sealed class EquipmentMonitoringServiceTests
{
    private static readonly Guid SensorId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid LineId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid SystemId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    // ------------------------------ Test infrastructure ------------------------------

    /// <summary>Snapshot of a request. The service disposes the real message, so it is copied on arrival.</summary>
    private sealed record RecordedRequest(HttpMethod Method, Uri Uri, string? Authorization);

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
        : HttpMessageHandler
    {
        private readonly ConcurrentQueue<RecordedRequest> _requests = new();

        public IReadOnlyCollection<RecordedRequest> Requests => _requests;
        public RecordedRequest Single => Assert.Single(_requests);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            _requests.Enqueue(new RecordedRequest(
                request.Method, request.RequestUri!, request.Headers.Authorization?.ToString()));
            return respond(request, ct);
        }
    }

    private static HttpResponseMessage Json<T>(T value, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = JsonContent.Create(value) };

    private static HttpResponseMessage Status(HttpStatusCode status) => new(status);

    private static StubHandler Respond(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        new((request, _) => Task.FromResult(respond(request)));

    private static EquipmentMonitoringService CreateService(StubHandler handler, string? token = "jwt-token")
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") };

        var storage = Substitute.For<ILocalStorageService>();
        storage.GetItemAsStringAsync("authToken", Arg.Any<CancellationToken>())
            .Returns(new ValueTask<string?>(token));

        return new EquipmentMonitoringService(http, storage);
    }

    // The default granularity is "day": the service requires exactly one flag, so an all-false default would throw.
    private static TelemetryAggregateParamsDto Params(DateTime start, DateTime finish, TelemetryGranularity? granularity = null) =>
        new(SensorId, LineId, start, finish,
            granularity ?? new TelemetryGranularity(false, true, false, false), null);

    private static DateTime Utc(int year, int month, int day, int hour = 0) =>
        new(year, month, day, hour, 0, 0, DateTimeKind.Utc);

    private static System.Collections.Specialized.NameValueCollection Query(RecordedRequest request) =>
        HttpUtility.ParseQueryString(request.Uri.Query);

    // ------------------------------ Simple reads: URL, verb and deserialization ------------------------------

    [Fact]
    public async Task LoadLinesAsync_CallsLinesEndpointAndReturnsItems()
    {
        var expected = new List<LineSummaryDto> { new(LineId, "Line A", "Bottling", 3) };
        var handler = Respond(_ => Json(expected));

        var result = await CreateService(handler).LoadLinesAsync();

        Assert.Equal(HttpMethod.Get, handler.Single.Method);
        Assert.Equal("/api/lines", handler.Single.Uri.AbsolutePath);
        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task LoadLinesAsync_NullBody_ReturnsEmptyList()
    {
        var handler = Respond(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("null", System.Text.Encoding.UTF8, "application/json")
        });

        var result = await CreateService(handler).LoadLinesAsync();

        Assert.Empty(result);
    }

    [Fact]
    public async Task LoadLineAsync_CallsLineByIdEndpoint()
    {
        var detail = new LineDetailDto(LineId, "Line A", "Bottling",
            [new EquipmentSystemDto(SystemId, "Filler", "Fills bottles", "Operational")]);
        var handler = Respond(_ => Json(detail));

        var result = await CreateService(handler).LoadLineAsync(LineId);

        Assert.Equal($"/api/lines/{LineId}", handler.Single.Uri.AbsolutePath);
        Assert.Equal("Filler", Assert.Single(result.Systems).Name);
    }

    [Fact]
    public async Task LoadLineAsync_NullBody_ThrowsInvalidOperation()
    {
        var handler = Respond(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("null", System.Text.Encoding.UTF8, "application/json")
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService(handler).LoadLineAsync(LineId));
    }

    [Fact]
    public async Task LoadLineStatusAsync_CallsLineStatusEndpoint()
    {
        var statuses = new List<EquipmentStatusDto> { new(SystemId, "Filler", EquipmentStates.Faulty, Utc(2025, 1, 1)) };
        var handler = Respond(_ => Json(statuses));

        var result = await CreateService(handler).LoadLineStatusAsync(LineId);

        Assert.Equal($"/api/lines/{LineId}/systems-status", handler.Single.Uri.AbsolutePath);
        Assert.Equal(EquipmentStates.Faulty, Assert.Single(result).Status);
    }

    [Fact]
    public async Task LoadEquipmentStatusAsync_CallsStatusEndpoint()
    {
        var status = new EquipmentStatusDto(SystemId, "Filler", EquipmentStates.Stopped, Utc(2025, 1, 1));
        var handler = Respond(_ => Json(status));

        var result = await CreateService(handler).LoadEquipmentStatusAsync(SystemId);

        Assert.Equal($"/api/systems/{SystemId}/status", handler.Single.Uri.AbsolutePath);
        Assert.Equal(EquipmentStates.Stopped, result.Status);
    }

    [Fact]
    public async Task LoadSensorsAsync_CallsSensorsEndpoint()
    {
        var sensors = new List<SensorDto> { new(SensorId, SystemId, "temperature") };
        var handler = Respond(_ => Json(sensors));

        var result = await CreateService(handler).LoadSensorsAsync(SystemId);

        Assert.Equal($"/api/systems/{SystemId}/sensors", handler.Single.Uri.AbsolutePath);
        Assert.Equal("temperature", Assert.Single(result).Type);
    }

    // ------------------------------ Authentication ------------------------------

    [Fact]
    public async Task Requests_AttachBearerTokenFromStorage()
    {
        var handler = Respond(_ => Json(new List<LineSummaryDto>()));

        await CreateService(handler, token: "my-jwt").LoadLinesAsync();

        Assert.Equal("Bearer my-jwt", handler.Single.Authorization);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Requests_WithoutToken_SendNoAuthorizationHeader(string? token)
    {
        var handler = Respond(_ => Json(new List<LineSummaryDto>()));

        await CreateService(handler, token).LoadLinesAsync();

        Assert.Null(handler.Single.Authorization);
    }

    [Fact]
    public async Task Requests_DoNotLeakTokenIntoSharedHttpClientDefaults()
    {
        var handler = Respond(_ => Json(new List<LineSummaryDto>()));
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") };
        var storage = Substitute.For<ILocalStorageService>();
        storage.GetItemAsStringAsync("authToken", Arg.Any<CancellationToken>())
            .Returns(new ValueTask<string?>("jwt"));

        await new EquipmentMonitoringService(http, storage).LoadLinesAsync();

        Assert.Null(http.DefaultRequestHeaders.Authorization);
    }

    // ------------------------------ Error handling ------------------------------

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ErrorStatusCodes_ThrowHttpRequestExceptionWithStatusCode(HttpStatusCode status)
    {
        var handler = Respond(_ => Status(status));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => CreateService(handler).LoadSensorsAsync(SystemId));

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

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => CreateService(handler).LoadLinesAsync(cts.Token));
    }

    // ------------------------------ LoadAggregateAsync (TEL-2) ------------------------------

    [Fact]
    public async Task LoadAggregateAsync_BuildsExpectedQueryString()
    {
        var aggregate = new TelemetryAggregatesInfoDto(1.5, 9.5, 5.0, 42);
        var handler = Respond(_ => Json(aggregate));
        var parameters = Params(Utc(2025, 1, 1), Utc(2025, 1, 2), new TelemetryGranularity(false, true, false, false));

        var result = await CreateService(handler).LoadAggregateAsync(parameters);

        var request = handler.Single;
        var query = Query(request);

        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/api/telemetria/agregado", request.Uri.AbsolutePath);
        Assert.Equal(SensorId.ToString(), query["equipmentId"]);
        Assert.Equal(LineId.ToString(), query["lineId"]);
        Assert.Equal("day", query["granularity"]);
        Assert.Null(query["granularity.hour"]); // The old flag-style keys are gone.
        Assert.Null(query["granularity.day"]);
        Assert.Null(query["granularity.week"]);
        Assert.Null(query["granularity.month"]);
        Assert.Null(query["type"]); // Null type is not sent at all.
        Assert.Equal(aggregate, result);
    }

    [Theory]
    [InlineData(true, false, false, false, "hour")]
    [InlineData(false, true, false, false, "day")]
    [InlineData(false, false, true, false, "week")]
    [InlineData(false, false, false, true, "month")]
    public async Task LoadAggregateAsync_SendsGranularityAsSingleString(
        bool hour, bool day, bool week, bool month, string expected)
    {
        var handler = Respond(_ => Json(new TelemetryAggregatesInfoDto(0, 0, 0, 0)));
        var parameters = Params(Utc(2025, 1, 1), Utc(2025, 1, 2), new TelemetryGranularity(hour, day, week, month));

        await CreateService(handler).LoadAggregateAsync(parameters);

        Assert.Equal(expected, Query(handler.Single)["granularity"]);
    }

    [Fact]
    public async Task LoadAggregateAsync_NoGranularityFlag_ThrowsBeforeCallingTheApi()
    {
        var handler = Respond(_ => Status(HttpStatusCode.OK));
        var parameters = Params(Utc(2025, 1, 1), Utc(2025, 1, 2), new TelemetryGranularity(false, false, false, false));

        await Assert.ThrowsAsync<ArgumentException>(() => CreateService(handler).LoadAggregateAsync(parameters));

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task LoadAggregateAsync_SendsDatesAsIsoUtc()
    {
        var handler = Respond(_ => Json(new TelemetryAggregatesInfoDto(0, 0, 0, 0)));
        var parameters = Params(Utc(2025, 3, 4, 5), Utc(2025, 3, 4, 6));

        await CreateService(handler).LoadAggregateAsync(parameters);

        var query = Query(handler.Single);
        var start = DateTime.Parse(query["start"]!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

        Assert.Equal(DateTimeKind.Utc, start.Kind);
        Assert.Equal(Utc(2025, 3, 4, 5), start);
    }

    [Fact]
    public async Task LoadAggregateAsync_UnspecifiedDatesAreTreatedAsUtc()
    {
        var handler = Respond(_ => Json(new TelemetryAggregatesInfoDto(0, 0, 0, 0)));
        var unspecified = new DateTime(2025, 3, 4, 5, 0, 0, DateTimeKind.Unspecified);
        var parameters = Params(unspecified, unspecified.AddHours(1));

        await CreateService(handler).LoadAggregateAsync(parameters);

        var start = DateTime.Parse(Query(handler.Single)["start"]!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        Assert.Equal(Utc(2025, 3, 4, 5), start); // No hour shift.
    }

    [Fact]
    public async Task LoadAggregateAsync_LocalDatesAreConvertedToUtc()
    {
        var handler = Respond(_ => Json(new TelemetryAggregatesInfoDto(0, 0, 0, 0)));
        var local = new DateTime(2025, 3, 4, 5, 0, 0, DateTimeKind.Local);
        var parameters = Params(local, local.AddHours(1));

        await CreateService(handler).LoadAggregateAsync(parameters);

        var start = DateTime.Parse(Query(handler.Single)["start"]!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        Assert.Equal(local.ToUniversalTime(), start);
    }

    [Fact]
    public async Task LoadAggregateAsync_EscapesType()
    {
        var handler = Respond(_ => Json(new TelemetryAggregatesInfoDto(0, 0, 0, 0)));
        var parameters = Params(Utc(2025, 1, 1), Utc(2025, 1, 2)) with { type = SensorType.Temperature };

        await CreateService(handler).LoadAggregateAsync(parameters);

        // If the value were not escaped, "&" would split it into a separate parameter.
        Assert.Equal(SensorType.Temperature.ToString(), Query(handler.Single)["type"]);
    }

    [Fact]
    public async Task LoadAggregateAsync_NullParameters_Throws()
    {
        var handler = Respond(_ => Status(HttpStatusCode.OK));

        await Assert.ThrowsAsync<ArgumentNullException>(() => CreateService(handler).LoadAggregateAsync(null!));
        Assert.Empty(handler.Requests);
    }

    // ------------------------------ LoadPeriodSeriesAsync ------------------------------

    /// <summary>Answers each TEL-2 call with the day-of-month of its start as the minimum, so order is verifiable.</summary>
    private static StubHandler SeriesHandler(TimeSpan? delay = null) => new(async (request, ct) =>
    {
        if (delay is { } d) await Task.Delay(d, ct);

        var start = DateTime.Parse(
            HttpUtility.ParseQueryString(request.RequestUri!.Query)["start"]!,
            CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

        return Json(new TelemetryAggregatesInfoDto(start.Day, start.Day + 1, start.Day + 0.5, 1));
    });

    [Fact]
    public async Task LoadPeriodSeriesAsync_ReturnsOnePointPerPeriodInChronologicalOrder()
    {
        var handler = SeriesHandler();
        var parameters = Params(Utc(2025, 1, 1), Utc(2025, 1, 6));

        var points = await CreateService(handler).LoadPeriodSeriesAsync(parameters, TelemetryPeriod.Day);

        Assert.Equal(5, points.Count);
        Assert.Equal(5, handler.Requests.Count);
        Assert.Equal([1, 2, 3, 4, 5], points.Select(p => (int)p.Aggregate.Min));
        Assert.Equal(points.OrderBy(p => p.PeriodStart).Select(p => p.PeriodStart), points.Select(p => p.PeriodStart));
        Assert.All(points, p => Assert.Equal(p.PeriodStart.AddDays(1), p.PeriodEnd));
    }

    [Fact]
    public async Task LoadPeriodSeriesAsync_ReplacesGranularityWithTheRequestedPeriod()
    {
        var handler = SeriesHandler();
        // The caller passes hour = true, but the period asked for is week.
        var parameters = Params(Utc(2025, 1, 6), Utc(2025, 1, 20), new TelemetryGranularity(true, false, false, false));

        await CreateService(handler).LoadPeriodSeriesAsync(parameters, TelemetryPeriod.Week);

        Assert.All(handler.Requests, r => Assert.Equal("week", Query(r)["granularity"]));
    }

    [Theory]
    [InlineData(TelemetryPeriod.Hour, "hour", 2)]
    [InlineData(TelemetryPeriod.Day, "day", 48)]
    [InlineData(TelemetryPeriod.Week, "week", 336)]
    public async Task LoadPeriodSeriesAsync_SendsTheGranularityStringOfEachPeriod(
        TelemetryPeriod period, string expected, int spanHours)
    {
        var handler = SeriesHandler();
        var start = Utc(2025, 1, 6);
        var parameters = Params(start, start.AddHours(spanHours));

        await CreateService(handler).LoadPeriodSeriesAsync(parameters, period);

        Assert.NotEmpty(handler.Requests);
        Assert.All(handler.Requests, r => Assert.Equal(expected, Query(r)["granularity"]));
    }

    [Fact]
    public async Task LoadPeriodSeriesAsync_LastPeriodIsCutAtFinish()
    {
        var handler = SeriesHandler();
        var finish = Utc(2025, 1, 1, 2).AddMinutes(30); // 2.5 hours
        var parameters = Params(Utc(2025, 1, 1), finish);

        var points = await CreateService(handler).LoadPeriodSeriesAsync(parameters, TelemetryPeriod.Hour);

        Assert.Equal(3, points.Count);
        Assert.Equal(finish, points[^1].PeriodEnd);
    }

    [Fact]
    public async Task LoadPeriodSeriesAsync_LimitsConcurrentCalls()
    {
        var current = 0;
        var max = 0;
        var handler = new StubHandler(async (_, ct) =>
        {
            var now = Interlocked.Increment(ref current);
            InterlockedMax(ref max, now);
            await Task.Delay(30, ct);
            Interlocked.Decrement(ref current);
            return Json(new TelemetryAggregatesInfoDto(0, 0, 0, 1));
        });
        var parameters = Params(Utc(2025, 1, 1), Utc(2025, 1, 2)); // 24 hourly periods

        await CreateService(handler).LoadPeriodSeriesAsync(parameters, TelemetryPeriod.Hour);

        Assert.Equal(24, handler.Requests.Count);
        Assert.InRange(max, 2, 4); // Parallel, but never above MaxParallelAggregateCalls (4).
    }

    [Fact]
    public async Task LoadPeriodSeriesAsync_EmptyRange_ThrowsBeforeCallingTheApi()
    {
        var handler = SeriesHandler();
        var parameters = Params(Utc(2025, 1, 1), Utc(2025, 1, 1));

        await Assert.ThrowsAsync<ArgumentException>(
            () => CreateService(handler).LoadPeriodSeriesAsync(parameters, TelemetryPeriod.Day));

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task LoadPeriodSeriesAsync_TooManyPeriods_ThrowsBeforeCallingTheApi()
    {
        var handler = SeriesHandler();
        var parameters = Params(Utc(2025, 1, 1), Utc(2025, 1, 1).AddHours(IEquipmentMonitoringService.MaxPeriodsPerSeries + 1));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => CreateService(handler).LoadPeriodSeriesAsync(parameters, TelemetryPeriod.Hour));

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task LoadPeriodSeriesAsync_OnePeriodFails_TheWholeSeriesFails()
    {
        // The second day returns 500; the rest answer normally.
        var handler = Respond(request =>
        {
            var start = DateTime.Parse(
                Query(new RecordedRequest(HttpMethod.Get, request.RequestUri!, null))["start"]!,
                CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

            return start.Day == 2
                ? Status(HttpStatusCode.InternalServerError)
                : Json(new TelemetryAggregatesInfoDto(0, 0, 0, 1));
        });
        var parameters = Params(Utc(2025, 1, 1), Utc(2025, 1, 4));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(handler).LoadPeriodSeriesAsync(parameters, TelemetryPeriod.Day));

        Assert.Equal(HttpStatusCode.InternalServerError, ex.StatusCode);
    }

    [Fact]
    public async Task LoadPeriodSeriesAsync_CancelledToken_ThrowsOperationCancelled()
    {
        var handler = SeriesHandler(delay: TimeSpan.FromSeconds(5));
        var parameters = Params(Utc(2025, 1, 1), Utc(2025, 1, 6));
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateService(handler).LoadPeriodSeriesAsync(parameters, TelemetryPeriod.Day, cts.Token));
    }

    [Fact]
    public async Task LoadPeriodSeriesAsync_NullParameters_Throws()
    {
        var handler = SeriesHandler();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => CreateService(handler).LoadPeriodSeriesAsync(null!, TelemetryPeriod.Day));
    }

    private static void InterlockedMax(ref int target, int value)
    {
        int seen;
        while (value > (seen = Volatile.Read(ref target)))
        {
            Interlocked.CompareExchange(ref target, value, seen);
        }
    }
}