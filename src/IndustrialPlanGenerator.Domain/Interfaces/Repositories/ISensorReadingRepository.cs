namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Telemetry;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Repository for sensor reading telemetry data.
/// </summary>
public interface ISensorReadingRepository
{
    /// <summary>
    /// Appends a single sensor reading.
    /// </summary>
    Task AppendAsync(SensorReading reading, CancellationToken ct = default);

    /// <summary>
    /// Appends multiple sensor readings in batch.
    /// </summary>
    Task AppendRangeAsync(IEnumerable<SensorReading> readings, CancellationToken ct = default);

    /// <summary>
    /// Gets sensor readings for an equipment within a time range.
    /// </summary>
    Task<IReadOnlyList<SensorReading>> GetByEquipmentAsync(Guid equipmentId, DateTime from, DateTime till, CancellationToken ct = default);

    /// <summary>
    /// Gets aggregated sensor readings for equipment/line within a time range.
    /// </summary>
    Task<IReadOnlyList<SensorReadingAggregate>> GetAggregateAsync(
        Guid? equipmentId, Guid? lineId, SensorType? type, DateTime from, DateTime till,
        TimeSpan bucket, CancellationToken ct = default);

    /// <summary>
    /// Gets the latest reading for a specific sensor.
    /// </summary>
    Task<SensorReading?> GetLastBySensorAsync(Guid sensorId, CancellationToken ct = default);
}