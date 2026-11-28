namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Represents a sensor attached to an equipment system.
/// </summary>
public class Sensor : Entity
{
    /// <summary>
    /// Gets or sets the equipment system identifier.
    /// </summary>
    public required Guid EquipmentId { get; set; }

    /// <summary>
    /// Gets or sets the sensor type.
    /// </summary>
    public required SensorType Type { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the parent equipment system.
    /// </summary>
    public EquipmentSystem Equipment { get; set; } = null!;
}