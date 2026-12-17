namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;

/// <summary>
/// Represents an equipment system within a production line.
/// </summary>
public class EquipmentSystem : Entity
{
    /// <summary>
    /// Gets or sets the equipment name.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets the equipment description.
    /// </summary>
    public required string Description { get; set; }

    /// <summary>
    /// Gets or sets the current operative state.
    /// </summary>
    public required string OperativeState { get; set; }

    /// <summary>
    /// Gets or sets the production line identifier.
    /// </summary>
    public required Guid LineId { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the parent production line.
    /// </summary>
    public ProductionLine ProductionLine { get; set; } = null!;

    /// <summary>
    /// Gets or sets the sensors attached to this equipment.
    /// </summary>
    public ICollection<Sensor> Sensors { get; set; } = new List<Sensor>();

    /// <summary>
    /// Gets or sets the maintenance tasks for this equipment.
    /// </summary>
    public ICollection<MaintenanceTask> MaintenanceTasks { get; set; } = new List<MaintenanceTask>();
}