namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Entities;

/// <summary>
/// Repository for plan assignment entities.
/// </summary>
public interface IPlanAssignmentRepository
{
    /// <summary>
    /// Gets a plan assignment by its identifier.
    /// </summary>
    Task<PlanAssignment?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all assignments for an operator.
    /// </summary>
    Task<IReadOnlyList<PlanAssignment>> GetByOperatorAsync(Guid operatorId, CancellationToken ct = default);

    /// <summary>
    /// Gets all assignments for a maintenance plan.
    /// </summary>
    Task<IReadOnlyList<PlanAssignment>> GetByPlanAsync(Guid planId, CancellationToken ct = default);
    Task<IReadOnlyList<PlanAssignment>> FindAsync(Guid? id, Guid? planId, Guid? operatorId, Guid? lineId, DateOnly?  date, CancellationToken ct = default);

    /// <summary>
    /// Checks if an assignment exists for a plan and operator (RI-35).
    /// </summary>
    Task<bool> IsThereAssignmentAsync(Guid planId, Guid operatorId, CancellationToken ct = default);

    /// <summary>
    /// Adds a new plan assignment.
    /// </summary>
    Task AddAsync(PlanAssignment assignment, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing plan assignment.
    /// </summary>
    void Update(PlanAssignment assignment);

    /// <summary>
    /// Removes a plan assignment.
    /// </summary>
    void Remove(PlanAssignment assignment);
}
