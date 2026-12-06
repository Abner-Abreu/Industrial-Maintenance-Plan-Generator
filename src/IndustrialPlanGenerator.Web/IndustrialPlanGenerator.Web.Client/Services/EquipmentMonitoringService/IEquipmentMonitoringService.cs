using IndustrialPlanGenerator.Services.Contracts.EquipmentStatus;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Sensors;
using IndustrialPlanGenerator.Services.Contracts.Telemetry;

namespace IndustrialPlanGenerator.Web.Client.Services.EquipmentMonitoringService;

/// <summary>
/// Data access used by the equipment monitoring page (equipment operational state and telemetry aggregates).
/// Implemented by the real HTTP service and by a fake used while the backend is not ready.
/// Every method may throw <see cref="HttpRequestException"/> with the status code returned by the API
/// (401 when the session expired, 403 when the user has no access to the line, 404 when the resource does not exist).
/// </summary>
public interface IEquipmentMonitoringService
{
    /// <summary>Maximum number of periods a single call to <see cref="LoadPeriodSeriesAsync"/> may request.</summary>
    const int MaxPeriodsPerSeries = 200;

    /// <summary>Loads the lines visible to the current user (LIN-1).</summary>
    Task<IReadOnlyList<LineSummaryDto>> LoadLinesAsync(CancellationToken ct = default);

    /// <summary>
    /// Loads the details of a line, including its systems (LIN-2).
    /// Used to fill the equipment selector.
    /// </summary>
    Task<LineDetailDto> LoadLineAsync(Guid lineId, CancellationToken ct = default);

    /// <summary>
    /// Loads the operational state of every equipment of a line (EST-2).
    /// This is the operator's dashboard, so it is the call meant to be refreshed periodically.
    /// </summary>
    Task<IReadOnlyList<EquipmentStatusDto>> LoadLineStatusAsync(Guid lineId, CancellationToken ct = default);

    /// <summary>Loads the operational state of a single equipment (EST-1).</summary>
    Task<EquipmentStatusDto> LoadEquipmentStatusAsync(Guid systemId, CancellationToken ct = default);

    /// <summary>
    /// Changes the operational state of an equipment (EST-3). Administrator and technician only.
    /// <paramref name="status"/> must be one of <see cref="EquipmentStates.All"/>;
    /// otherwise the API answers 400.
    /// </summary>
    /// <returns>The updated state.</returns>
    Task<EquipmentStatusDto> UpdateEquipmentStatusAsync(Guid systemId, string status, CancellationToken ct = default);

    /// <summary>
    /// Loads the sensors of an equipment (SEN-1). Operators receive 403.
    /// </summary>
    Task<IReadOnlyList<SensorDto>> LoadSensorsAsync(Guid systemId, CancellationToken ct = default);

    /// <summary>
    /// Loads one aggregate (minimum, maximum, average and quantity) for the whole requested range (TEL-2).
    /// <see cref="TelemetryAggregateParamsDto.Start"/> and <see cref="TelemetryAggregateParamsDto.Finish"/>
    /// are expected in UTC.
    /// </summary>
    Task<TelemetryAggregatesInfoDto> LoadAggregateAsync(
        TelemetryAggregateParamsDto parameters, CancellationToken ct = default);

    /// <summary>
    /// Loads the aggregates of a range split into consecutive periods (hour, day, week or month),
    /// one point per period, in chronological order. The API returns one aggregate per call, so the
    /// range is split here and TEL-2 is called once per period.
    /// The granularity inside <paramref name="parameters"/> is ignored and replaced by <paramref name="period"/>.
    /// Throws <see cref="ArgumentException"/> when the range is empty and
    /// <see cref="ArgumentOutOfRangeException"/> when it produces more than <see cref="MaxPeriodsPerSeries"/> periods.
    /// </summary>
    Task<IReadOnlyList<TelemetryPeriodPoint>> LoadPeriodSeriesAsync(
        TelemetryAggregateParamsDto parameters, TelemetryPeriod period, CancellationToken ct = default);
}

/// <summary>Period used to split a telemetry range into aggregated points.</summary>
public enum TelemetryPeriod
{
    Hour,
    Day,
    Week,
    Month
}

/// <summary>Aggregate of one period of a telemetry series.</summary>
/// <param name="PeriodStart">Start of the period (UTC, inclusive).</param>
/// <param name="PeriodEnd">End of the period (UTC, exclusive).</param>
/// <param name="Aggregate">Aggregate computed by the API for that period.</param>
public sealed record TelemetryPeriodPoint(DateTime PeriodStart, DateTime PeriodEnd, TelemetryAggregatesInfoDto Aggregate);

/// <summary>Helpers shared by every <see cref="IEquipmentMonitoringService"/> implementation.</summary>
public static class TelemetryPeriods
{
    /// <summary>
    /// Splits <c>[start, finish)</c> into consecutive periods. The last period is cut at <paramref name="finish"/>.
    /// </summary>
    /// <exception cref="ArgumentException">The range is empty or reversed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The range produces more than <see cref="IEquipmentMonitoringService.MaxPeriodsPerSeries"/> periods.
    /// </exception>
    public static IReadOnlyList<(DateTime Start, DateTime End)> Split(
        DateTime start, DateTime finish, TelemetryPeriod period)
    {
        if (finish <= start)
        {
            throw new ArgumentException("The finish of the range must be after its start.", nameof(finish));
        }

        var periods = new List<(DateTime Start, DateTime End)>();
        var cursor = start;

        while (cursor < finish)
        {
            if (periods.Count >= IEquipmentMonitoringService.MaxPeriodsPerSeries)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(finish),
                    $"The range produces more than {IEquipmentMonitoringService.MaxPeriodsPerSeries} periods. Narrow the range or use a larger period.");
            }

            var next = Advance(cursor, period);
            var end = next < finish ? next : finish;
            periods.Add((cursor, end));
            cursor = next;
        }

        return periods;
    }

    /// <summary>Builds the API granularity with only the flag of <paramref name="period"/> turned on.</summary>
    public static TelemetryGranularity ToGranularity(TelemetryPeriod period) => period switch
    {
        TelemetryPeriod.Hour => new TelemetryGranularity(true, false, false, false),
        TelemetryPeriod.Day => new TelemetryGranularity(false, true, false, false),
        TelemetryPeriod.Week => new TelemetryGranularity(false, false, true, false),
        TelemetryPeriod.Month => new TelemetryGranularity(false, false, false, true),
        _ => throw new ArgumentOutOfRangeException(nameof(period), period, "Unknown telemetry period.")
    };

    private static DateTime Advance(DateTime value, TelemetryPeriod period) => period switch
    {
        TelemetryPeriod.Hour => value.AddHours(1),
        TelemetryPeriod.Day => value.AddDays(1),
        TelemetryPeriod.Week => value.AddDays(7),
        TelemetryPeriod.Month => value.AddMonths(1),
        _ => throw new ArgumentOutOfRangeException(nameof(period), period, "Unknown telemetry period.")
    };
}