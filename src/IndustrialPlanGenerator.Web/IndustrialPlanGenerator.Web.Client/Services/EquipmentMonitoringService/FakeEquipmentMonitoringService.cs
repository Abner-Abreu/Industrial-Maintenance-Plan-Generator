using System.Net;
using IndustrialPlanGenerator.Services.Contracts.EquipmentStatus;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Sensors;
using IndustrialPlanGenerator.Services.Contracts.Telemetry;

namespace IndustrialPlanGenerator.Web.Client.Services.EquipmentMonitoringService;

/// <summary>
/// In-memory fake of <see cref="IEquipmentMonitoringService"/> with hardcoded data.
/// Used while the backend is not ready. Equipment state changes are kept while the instance lives,
/// so register it as a singleton to keep them between pages.
/// </summary>
public sealed class FakeEquipmentMonitoringService : IEquipmentMonitoringService
{
    private static readonly TimeSpan Latency = TimeSpan.FromMilliseconds(120);

    private static readonly Guid BottlingLineId = Id(1);
    private static readonly Guid PackagingLineId = Id(2);

    private readonly object _gate = new();
    private readonly List<FakeLine> _lines;
    private readonly List<FakeEquipment> _equipment;
    private readonly List<SensorDto> _sensors;

    public FakeEquipmentMonitoringService()
    {
        var now = DateTime.UtcNow;

        _lines =
        [
            new FakeLine(BottlingLineId, "Bottling Line A", "Filling and capping of bottles"),
            new FakeLine(PackagingLineId, "Packaging Line B", "Boxing and palletizing")
        ];

        _equipment =
        [
            new FakeEquipment(Id(11), BottlingLineId, "Rotary Filler", "Fills the bottles", EquipmentStates.Operational, now.AddMinutes(-30)),
            new FakeEquipment(Id(12), BottlingLineId, "Capping Machine", "Seals the bottles", EquipmentStates.UnderMaintenance, now.AddHours(-2)),
            new FakeEquipment(Id(13), BottlingLineId, "Conveyor Belt 1", "Moves the bottles", EquipmentStates.Faulty, now.AddMinutes(-5)),
            new FakeEquipment(Id(21), PackagingLineId, "Case Packer", "Packs bottles into boxes", EquipmentStates.Operational, now.AddHours(-1)),
            new FakeEquipment(Id(22), PackagingLineId, "Palletizer", "Stacks boxes on pallets", EquipmentStates.Stopped, now.AddHours(-6))
        ];

        _sensors =
        [
            new SensorDto(Id(101), Id(11), "Temperature"),
            new SensorDto(Id(102), Id(11), "Pressure"),
            new SensorDto(Id(103), Id(12), "Vibration"),
            new SensorDto(Id(104), Id(13), "Temperature"),
            new SensorDto(Id(105), Id(13), "Vibration"),
            new SensorDto(Id(106), Id(21), "Pressure"),
            new SensorDto(Id(107), Id(22), "Temperature")
        ];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LineSummaryDto>> LoadLinesAsync(CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        lock (_gate)
        {
            return _lines
                .Select(l => new LineSummaryDto(l.Id, l.Name, l.ProductiveProcess, _equipment.Count(e => e.LineId == l.Id)))
                .ToList();
        }
    }

    /// <inheritdoc />
    public async Task<LineDetailDto> LoadLineAsync(Guid lineId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        lock (_gate)
        {
            var line = FindLine(lineId);
            var systems = _equipment
                .Where(e => e.LineId == lineId)
                .Select(e => new EquipmentSystemDto(e.Id, e.Name, e.Description, e.Status))
                .ToList();

            return new LineDetailDto(line.Id, line.Name, line.ProductiveProcess, systems);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EquipmentStatusDto>> LoadLineStatusAsync(Guid lineId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        lock (_gate)
        {
            FindLine(lineId);
            return _equipment.Where(e => e.LineId == lineId).Select(ToStatusDto).ToList();
        }
    }

    /// <inheritdoc />
    public async Task<EquipmentStatusDto> LoadEquipmentStatusAsync(Guid systemId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        lock (_gate)
        {
            return ToStatusDto(FindEquipment(systemId));
        }
    }

    /// <inheritdoc />
    public async Task<EquipmentStatusDto> UpdateEquipmentStatusAsync(
        Guid systemId, string status, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        if (!EquipmentStates.All.Contains(status))
        {
            throw new HttpRequestException("Invalid equipment state.", inner: null, HttpStatusCode.BadRequest);
        }

        lock (_gate)
        {
            var equipment = FindEquipment(systemId);
            equipment.Status = status;
            equipment.LastUpdated = DateTime.UtcNow;
            return ToStatusDto(equipment);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SensorDto>> LoadSensorsAsync(Guid systemId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        lock (_gate)
        {
            FindEquipment(systemId);
            return _sensors.Where(s => s.SystemId == systemId).ToList();
        }
    }

    /// <inheritdoc />
    public async Task<TelemetryAggregatesInfoDto> LoadAggregateAsync(
        TelemetryAggregateParamsDto parameters, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        await SimulateLatencyAsync(ct);
        return BuildAggregate(parameters);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TelemetryPeriodPoint>> LoadPeriodSeriesAsync(
        TelemetryAggregateParamsDto parameters, TelemetryPeriod period, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        await SimulateLatencyAsync(ct);

        var granularity = TelemetryPeriods.ToGranularity(period);

        return TelemetryPeriods.Split(parameters.Start, parameters.Finish, period)
            .Select(p => new TelemetryPeriodPoint(
                p.Start,
                p.End,
                BuildAggregate(parameters with { Start = p.Start, Finish = p.End, Granularity = granularity })))
            .ToList();
    }

    /// <summary>
    /// Builds a repeatable aggregate: the same sensor and period always produce the same values.
    /// </summary>
    private static TelemetryAggregatesInfoDto BuildAggregate(TelemetryAggregateParamsDto parameters)
    {
        var random = new Random(HashCode.Combine(parameters.id, parameters.Start.Ticks));

        var min = 40 + random.NextDouble() * 10;
        var max = min + 10 + random.NextDouble() * 30;
        var avg = min + (max - min) * (0.3 + random.NextDouble() * 0.4);

        var quantity = parameters.Granularity switch
        {
            { hour: true } => 60,
            { day: true } => 1_440,
            { week: true } => 10_080,
            { month: true } => 43_200,
            _ => (int)Math.Max(1, (parameters.Finish - parameters.Start).TotalMinutes)
        };

        return new TelemetryAggregatesInfoDto(Math.Round(min, 2), Math.Round(max, 2), Math.Round(avg, 2), quantity);
    }

    private static EquipmentStatusDto ToStatusDto(FakeEquipment e) =>
        new(e.Id, e.Name, e.Status, e.LastUpdated);

    private FakeLine FindLine(Guid lineId) =>
        _lines.FirstOrDefault(l => l.Id == lineId) ?? throw NotFound($"Line {lineId} not found.");

    private FakeEquipment FindEquipment(Guid systemId) =>
        _equipment.FirstOrDefault(e => e.Id == systemId) ?? throw NotFound($"Equipment {systemId} not found.");

    private static HttpRequestException NotFound(string message) =>
        new(message, inner: null, HttpStatusCode.NotFound);

    private static Task SimulateLatencyAsync(CancellationToken ct) => Task.Delay(Latency, ct);

    /// <summary>Builds a readable, stable GUID from a number.</summary>
    private static Guid Id(int number) => new($"00000000-0000-0000-0000-{number:D12}");

    private sealed record FakeLine(Guid Id, string Name, string ProductiveProcess);

    private sealed class FakeEquipment(
        Guid id, Guid lineId, string name, string description, string status, DateTime lastUpdated)
    {
        public Guid Id { get; } = id;
        public Guid LineId { get; } = lineId;
        public string Name { get; } = name;
        public string Description { get; } = description;
        public string Status { get; set; } = status;
        public DateTime LastUpdated { get; set; } = lastUpdated;
    }
}