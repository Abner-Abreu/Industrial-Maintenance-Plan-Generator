namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Entities;

/// <summary>
/// Repository for task execution entities.
/// </summary>
public interface ITaskExecutionRepository
{
    /// <summary>
    /// Gets a task execution by its identifier.
    /// </summary>
    Task<TaskExecution?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all executions for a plan assignment.
    /// </summary>
    Task<IReadOnlyList<TaskExecution>> GetByAssigmentAsync(Guid assignmentId, CancellationToken ct = default);

    /// <summary>
    /// Checks if there are unfulfilled executions for an assignment (RI-34).
    /// </summary>
    Task<bool> IsThereUnfulfilledExecutionAsync(Guid executionId, CancellationToken ct = default);

    /// <summary>
    /// Get all task executions in a specific line
    /// </summary>
    Task<IReadOnlyList<TaskExecution>> GetByLineAsync(Guid lineId, CancellationToken ct = default);

    /// <summary>
    /// Adds a new task execution.
    /// </summary>
    Task AddAsync(TaskExecution execution, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing task execution.
    /// </summary>
    void Update(TaskExecution execution);
}