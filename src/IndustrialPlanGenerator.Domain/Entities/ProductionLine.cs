namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;

/// <summary>
/// Represents a production line in the facility.
/// </summary>
public class ProductionLine : Entity
{
    /// <summary>
    /// Gets or sets the production line name.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets the productive process description.
    /// </summary>
    public required string ProductiveProcess { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the equipment systems in this line.
    /// </summary>
    public ICollection<EquipmentSystem> EquipmentSystems { get; set; } = new List<EquipmentSystem>();

    /// <summary>
    /// Gets or sets the technician line assignments.
    /// </summary>
    public ICollection<TechnicianLine> TechnicianLines { get; set; } = new List<TechnicianLine>();

    /// <summary>
    /// Gets or sets the operator line assignments.
    /// </summary>
    public ICollection<OperatorLine> Operators { get; set; } = new List<OperatorLine>();

    /// <summary>
    /// Gets or sets the maintenance plans for this line.
    /// </summary>
    public ICollection<MaintenancePlan> MaintenancePlans { get; set; } = new List<MaintenancePlan>();
}
