namespace IndustrialPlanGenerator.Domain.Exceptions;

/// <summary>
/// Base exception for domain-level errors.
/// </summary>
public class DomainException : Exception
{
    /// <summary>
    /// Initializes a new instance.
    /// </summary>
    public DomainException() { }

    /// <summary>
    /// Initializes a new instance with a message.
    /// </summary>
    public DomainException(string message)
        : base(message) { }

    /// <summary>
    /// Initializes a new instance with a message and inner exception.
    /// </summary>
    public DomainException(string message, Exception innerException)
        : base(message, innerException) { }
}