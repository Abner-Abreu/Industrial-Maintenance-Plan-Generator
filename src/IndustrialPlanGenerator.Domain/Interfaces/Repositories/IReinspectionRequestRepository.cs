namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Repository for reinspection request entities.
/// </summary>
public interface IReinspectionRequestRepository
{
    /// <summary>
    /// Gets a reinspection request by its identifier.
    /// </summary>
    Task<ReinspectionRequest?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all reinspection requests for an operator.
    /// </summary>
    Task<IReadOnlyList<ReinspectionRequest>> GetByOperatorAsync(Guid operatorId, CancellationToken ct = default);

    /// <summary>
    /// Get all tasks that complain with the parameters sends (if a parameter is null if ignored)
    /// </summary>
    Task<IReadOnlyList<ReinspectionRequest>> FindAsync(
    Guid? lineId, Guid? operatorId, Guid? techId,
    ReinspectionStatus? status,
    CancellationToken ct = default);

    /// <summary>
    /// Adds a new reinspection request.
    /// </summary>
    Task AddAsync(ReinspectionRequest request, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing reinspection request.
    /// </summary>
    void Update(ReinspectionRequest request);
}
