namespace IndustrialPlanGenerator.Domain.Exceptions;

/// <summary>
/// Exception thrown when plan generation fails.
/// </summary>
public class PlanGenerationException : DomainException
{
    /// <summary>
    /// Initializes a new instance.
    /// </summary>
    public PlanGenerationException() { }

    /// <summary>
    /// Initializes a new instance with a message.
    /// </summary>
    public PlanGenerationException(string message)
        : base(message) { }

    /// <summary>
    /// Initializes a new instance with a message and inner exception.
    /// </summary>
    public PlanGenerationException(string message, Exception innerException)
        : base(message, innerException) { }
}