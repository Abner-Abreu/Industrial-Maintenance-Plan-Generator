namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;

/// <summary>
/// Represents a work shift schedule.
/// </summary>
public class Shift : Entity
{
    /// <summary>
    /// Gets or sets the shift name.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets the shift schedule description.
    /// </summary>
    public required string Schedule { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the operators assigned to this shift.
    /// </summary>
    public ICollection<Operator> Operators { get; set; } = new List<Operator>();
}