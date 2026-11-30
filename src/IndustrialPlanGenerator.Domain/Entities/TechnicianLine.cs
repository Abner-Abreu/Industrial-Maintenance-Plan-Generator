namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Junction entity linking a technician to a production line with permissions.
/// </summary>
public class TechnicianLine
{
    /// <summary>
    /// Gets or sets the technician identifier.
    /// </summary>
    public required Guid TechnicianId { get; set; }

    /// <summary>
    /// Gets or sets the production line identifier.
    /// </summary>
    public required Guid LineId { get; set; }

    /// <summary>
    /// Gets or sets the technician permission on this line.
    /// </summary>
    public required TechnicianPermission Permission { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the technician.
    /// </summary>
    public Technician Technician { get; set; } = null!;

    /// <summary>
    /// Gets or sets the production line.
    /// </summary>
    public ProductionLine Line { get; set; } = null!;
}