namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Entities;

/// <summary>
/// Repository for operator entities.
/// </summary>
public interface IOperatorRepository
{
    /// <summary>
    /// Gets an operator by its identifier.
    /// </summary>
    Task<Operator?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets an operator with shift and line assignments.
    /// </summary>
    Task<Operator?> GetWithShiftAndLinesAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all operators assigned to a production line.
    /// </summary>
    Task<IReadOnlyList<Operator>> GetByLineAsync(Guid lineId, CancellationToken ct = default);

    /// <summary>
    /// Adds a new operator.
    /// </summary>
    Task AddAsync(Operator Operator, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing operator.
    /// </summary>
    void Update(Operator Operator);

    /// <summary>
    /// Removes an operator.
    /// </summary>
    void Remove(Operator Operator);
}