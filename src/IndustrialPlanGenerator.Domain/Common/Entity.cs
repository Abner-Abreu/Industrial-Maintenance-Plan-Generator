namespace IndustrialPlanGenerator.Domain.Common;

/// <summary>
/// Base class for all domain entities providing identity-based equality.
/// </summary>
public abstract class Entity
{
    /// <summary>
    /// Unique identifier generated as Guid v7 (timestamp-ordered).
    /// </summary>
    public required Guid Id { get; init; } = Guid.CreateVersion7();

    /// <inheritdoc />
    public override bool Equals(object? obj)
        => obj is Entity other && Id == other.Id;

    /// <inheritdoc />
    public override int GetHashCode() => Id.GetHashCode();

    /// <summary>
    /// Equality operator based on Id.
    /// </summary>
    public static bool operator ==(Entity? a, Entity? b) => a?.Id == b?.Id;

    /// <summary>
    /// Inequality operator based on Id.
    /// </summary>
    public static bool operator !=(Entity? a, Entity? b) => !(a == b);
}