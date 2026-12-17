namespace IndustrialPlanGenerator.Domain.Telemetry;

/// <summary>
/// Represents the current operating status of equipment (cached for RNF-03).
/// </summary>
public sealed class EquipmentStatus
{
    /// <summary>
    /// Gets or sets the equipment identifier.
    /// </summary>
    public Guid EquipmentId { get; set; }

    /// <summary>
    /// Gets or sets the current operating status string.
    /// </summary>
    public required string OperatingStatus { get; set; }

    /// <summary>
    /// Gets or sets the last update timestamp.
    /// </summary>
    public DateTime LastUpdated { get; set; }
}