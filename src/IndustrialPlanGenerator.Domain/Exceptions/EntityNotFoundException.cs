namespace IndustrialPlanGenerator.Domain.Exceptions;

/// <summary>
/// Exception thrown when a requested entity is not found.
/// </summary>
public class EntityNotFoundException : DomainException
{
    /// <summary>
    /// Gets the type of the entity that was not found.
    /// </summary>
    public Type EntityType { get; }

    /// <summary>
    /// Gets the identifier of the entity that was not found.
    /// </summary>
    public object Id { get; }

    /// <summary>
    /// Initializes a new instance with entity type and id.
    /// </summary>
    public EntityNotFoundException(Type entityType, object id)
        : base($"{entityType.Name} with id '{id}' was not found.")
    {
        EntityType = entityType;
        Id = id;
    }

    /// <summary>
    /// Initializes a new instance with entity name and id.
    /// </summary>
    public EntityNotFoundException(string entityName, object id)
        : base($"{entityName} with id '{id}' was not found.")
    {
        EntityType = null!;
        Id = id;
    }
}