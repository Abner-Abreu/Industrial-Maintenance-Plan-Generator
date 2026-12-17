namespace IndustrialPlanGenerator.Domain.Telemetry;

using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Represents a single sensor reading from equipment monitoring.
/// </summary>
public sealed class SensorReading
{
    /// <summary>
    /// Gets or sets the reading identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the sensor identifier.
    /// </summary>
    public Guid SensorId { get; set; }

    /// <summary>
    /// Gets or sets the equipment identifier.
    /// </summary>
    public Guid EquipmentId { get; set; }

    /// <summary>
    /// Gets or sets the production line identifier.
    /// </summary>
    public Guid LineId { get; set; }

    /// <summary>
    /// Gets or sets the sensor type.
    /// </summary>
    public SensorType Type { get; set; }

    /// <summary>
    /// Gets or sets the measured value.
    /// </summary>
    public double Value { get; set; }

    /// <summary>
    /// Gets or sets the reading timestamp.
    /// </summary>
    public DateTime Timestamp { get; set; }
}