namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;

/// <summary>
/// Represents a system administrator user.
/// </summary>
public class Administrator : Entity, ISoftDeletable
{
    /// <inheritdoc />
    public bool IsDeleted { get; set; }
}