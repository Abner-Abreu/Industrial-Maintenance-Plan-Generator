namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Base user entity with authentication credentials.
/// </summary>
public class User : Entity, ISoftDeletable
{
    /// <summary>
    /// Gets or sets the user display name.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets the user role.
    /// </summary>
    public required UserRole Role { get; set; }

    /// <summary>
    /// Gets or sets the password hash (credentials).
    /// </summary>
    public required string Credentials { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }
}