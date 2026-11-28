namespace IndustrialPlanGenerator.Domain.Exceptions;

using IndustrialPlanGenerator.Domain.Entities;

/// <summary>
/// Exception thrown when a plan operation is invalid for the current state.
/// </summary>
public class InvalidPlanStateException : DomainException
{
    /// <summary>
    /// Gets the current plan state.
    /// </summary>
    public PlanStatus CurrentState { get; }

    /// <summary>
    /// Gets the allowed states for the operation.
    /// </summary>
    public PlanStatus[] AllowedStates { get; }

    /// <summary>
    /// Initializes a new instance with current and allowed states.
    /// </summary>
    public InvalidPlanStateException(PlanStatus current, params PlanStatus[] allowed)
        : base($"Plan is in state '{current}'. Allowed states: {string.Join(", ", allowed)}")
    {
        CurrentState = current;
        AllowedStates = allowed;
    }

    /// <summary>
    /// Initializes a new instance with a custom message.
    /// </summary>
    public InvalidPlanStateException(string message)
        : base(message)
    {
        CurrentState = default;
        AllowedStates = [];
    }
}