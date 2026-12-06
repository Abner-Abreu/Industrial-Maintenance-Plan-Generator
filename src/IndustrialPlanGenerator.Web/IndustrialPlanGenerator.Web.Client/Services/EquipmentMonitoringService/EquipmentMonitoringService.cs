using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using IndustrialPlanGenerator.Services.Contracts.EquipmentStatus;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Sensors;
using IndustrialPlanGenerator.Services.Contracts.Telemetry;

namespace IndustrialPlanGenerator.Web.Client.Services.EquipmentMonitoringService;

/// <summary>
/// Service for the equipment monitoring page (LIN-1, LIN-2, EST-1 to EST-3, SEN-1 and TEL-2).
/// Every endpoint requires an authenticated user, so the JWT is attached to every request.
/// Uses the shared contract DTOs directly.
/// </summary>
public sealed class EquipmentMonitoringService(HttpClient http, ILocalStorageService storage)
    : IEquipmentMonitoringService
{
    private const string LinesUrl = "api/lines";
    private const string SystemsUrl = "api/systems";
    private const string AggregatesUrl = "api/telemetria/agregado";

    // Same key used by AuthService and JwtAuthStateProvider.
    private const string TokenKey = "authToken";

    // Maximum number of TEL-2 calls in flight at the same time, so a long series does not flood the API.
    private const int MaxParallelAggregateCalls = 4;

    /// <inheritdoc />
    public async Task<IReadOnlyList<LineSummaryDto>> LoadLinesAsync(CancellationToken ct = default)
    {
        return await SendAsync<List<LineSummaryDto>>(HttpMethod.Get, LinesUrl, body: null, ct) ?? [];
    }

    /// <inheritdoc />
    public async Task<LineDetailDto> LoadLineAsync(Guid lineId, CancellationToken ct = default)
    {
        return await SendAsync<LineDetailDto>(HttpMethod.Get, $"{LinesUrl}/{lineId}", body: null, ct)
               ?? throw new InvalidOperationException($"Line {lineId} returned an empty response.");
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EquipmentStatusDto>> LoadLineStatusAsync(Guid lineId, CancellationToken ct = default)
    {
        return await SendAsync<List<EquipmentStatusDto>>(
                   HttpMethod.Get, $"{LinesUrl}/{lineId}/systems-status", body: null, ct) ?? [];
    }

    /// <inheritdoc />
    public async Task<EquipmentStatusDto> LoadEquipmentStatusAsync(Guid systemId, CancellationToken ct = default)
    {
        return await SendAsync<EquipmentStatusDto>(HttpMethod.Get, $"{SystemsUrl}/{systemId}/status", body: null, ct)
               ?? throw new InvalidOperationException($"Status of equipment {systemId} returned an empty response.");
    }

    /// <inheritdoc />
    public async Task<EquipmentStatusDto> UpdateEquipmentStatusAsync(
        Guid systemId, string status, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(status);

        var request = new UpdateEquipmentStatusRequest(status);
        return await SendAsync<EquipmentStatusDto>(HttpMethod.Put, $"{SystemsUrl}/{systemId}/status", request, ct)
               ?? throw new InvalidOperationException($"Status update of equipment {systemId} returned an empty response.");
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SensorDto>> LoadSensorsAsync(Guid systemId, CancellationToken ct = default)
    {
        return await SendAsync<List<SensorDto>>(HttpMethod.Get, $"{SystemsUrl}/{systemId}/sensors", body: null, ct) ?? [];
    }

    /// <inheritdoc />
    public async Task<TelemetryAggregatesInfoDto> LoadAggregateAsync(
        TelemetryAggregateParamsDto parameters, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        return await SendAsync<TelemetryAggregatesInfoDto>(HttpMethod.Get, BuildAggregateUrl(parameters), body: null, ct)
               ?? throw new InvalidOperationException("The telemetry aggregate returned an empty response.");
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TelemetryPeriodPoint>> LoadPeriodSeriesAsync(
        TelemetryAggregateParamsDto parameters, TelemetryPeriod period, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var periods = TelemetryPeriods.Split(parameters.Start, parameters.Finish, period);
        var granularity = TelemetryPeriods.ToGranularity(period);
        var points = new TelemetryPeriodPoint[periods.Count];

        await Parallel.ForEachAsync(
            Enumerable.Range(0, periods.Count),
            new ParallelOptions { MaxDegreeOfParallelism = MaxParallelAggregateCalls, CancellationToken = ct },
            async (index, token) =>
            {
                var (start, end) = periods[index];
                var periodParameters = parameters with { Start = start, Finish = end, Granularity = granularity };
                var aggregate = await LoadAggregateAsync(periodParameters, token);
                points[index] = new TelemetryPeriodPoint(start, end, aggregate);
            });

        return points;
    }

    /// <summary>
    /// Builds the TEL-2 URL. The API declares the parameters as a complex type on a GET, so they are sent
    /// in the query string. If the binding of the API changes, this is the only place to adjust.
    /// </summary>
    private static string BuildAggregateUrl(TelemetryAggregateParamsDto p)
    {
        var query = new List<string>
        {
            $"id={p.id}",
            $"name={Uri.EscapeDataString(p.Name ?? string.Empty)}",
            $"lineId={p.lineId}",
            $"start={Uri.EscapeDataString(FormatUtc(p.Start))}",
            $"finish={Uri.EscapeDataString(FormatUtc(p.Finish))}",
            $"granularity.hour={FormatBool(p.Granularity.hour)}",
            $"granularity.day={FormatBool(p.Granularity.day)}",
            $"granularity.week={FormatBool(p.Granularity.week)}",
            $"granularity.month={FormatBool(p.Granularity.month)}"
        };

        if (p.type is not null)
        {
            query.Add($"type={Uri.EscapeDataString(p.type.Value.ToString())}");
        }

        return $"{AggregatesUrl}?{string.Join('&', query)}";
    }

    private static string FormatBool(bool value) => value ? "true" : "false";

    /// <summary>Formats a date as an ISO 8601 UTC value. Unspecified dates are treated as UTC.</summary>
    private static string FormatUtc(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();
        return utc.ToString("O", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Sends a request and deserializes the JSON response body.
    /// </summary>
    private async Task<T?> SendAsync<T>(HttpMethod method, string url, object? body, CancellationToken ct)
    {
        using var response = await SendCoreAsync(method, url, body, ct);
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    /// <summary>
    /// Builds and sends a request with the JWT attached to this request only.
    /// The bearer header is not set on the shared HttpClient so it never leaks into other services (e.g. login).
    /// The caller owns (and must dispose) the returned response.
    /// </summary>
    private async Task<HttpResponseMessage> SendCoreAsync(
        HttpMethod method, string url, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, url);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        var token = await storage.GetItemAsStringAsync(TokenKey, ct);
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var response = await http.SendAsync(request, ct);

        try
        {
            response.EnsureSuccessStatusCode(); // Throws HttpRequestException with StatusCode set.
            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }
}