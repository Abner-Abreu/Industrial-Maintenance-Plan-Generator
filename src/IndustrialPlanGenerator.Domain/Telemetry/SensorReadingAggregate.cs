namespace IndustrialPlanGenerator.Domain.Telemetry;

using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Represents aggregated sensor readings over a time bucket.
/// </summary>
public sealed class SensorReadingAggregate
{
    /// <summary>
    /// Gets or sets the equipment identifier (nullable for cross-equipment aggregates).
    /// </summary>
    public Guid? EquipmentId { get; set; }

    /// <summary>
    /// Gets or sets the production line identifier (nullable for cross-line aggregates).
    /// </summary>
    public Guid? LineId { get; set; }

    /// <summary>
    /// Gets or sets the sensor type.
    /// </summary>
    public SensorType Type { get; set; }

    /// <summary>
    /// Gets or sets the time bucket start.
    /// </summary>
    public DateTime Bucket { get; set; }

    /// <summary>
    /// Gets or sets the average value in the bucket.
    /// </summary>
    public double Average { get; set; }

    /// <summary>
    /// Gets or sets the minimum value in the bucket.
    /// </summary>
    public double Min { get; set; }

    /// <summary>
    /// Gets or sets the maximum value in the bucket.
    /// </summary>
    public double Max { get; set; }

    /// <summary>
    /// Gets or sets the reading count in the bucket.
    /// </summary>
    public long Count { get; set; }
}