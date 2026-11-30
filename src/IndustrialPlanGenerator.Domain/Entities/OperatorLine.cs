namespace IndustrialPlanGenerator.Domain.Entities;

/// <summary>
/// Junction entity linking an operator to a production line.
/// </summary>
public class OperatorLine
{
    /// <summary>
    /// Gets or sets the operator identifier.
    /// </summary>
    public required Guid OperatorId { get; set; }

    /// <summary>
    /// Gets or sets the production line identifier.
    /// </summary>
    public required Guid LineId { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the operator.
    /// </summary>
    public Operator Operator { get; set; } = null!;

    /// <summary>
    /// Gets or sets the production line.
    /// </summary>
    public ProductionLine Line { get; set; } = null!;
}