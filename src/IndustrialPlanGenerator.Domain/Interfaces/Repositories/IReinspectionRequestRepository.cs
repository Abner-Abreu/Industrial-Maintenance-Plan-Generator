namespace IndustrialPlanGenerator.Domain.Repositories;

using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;

public interface IReinspectionRequestRepository
{
    Task<ReinspectionRequest?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<ReinspectionRequest>> GetByOperatorAsync(Guid operatorId, CancellationToken ct = default);
    Task<IReadOnlyList<ReinspectionRequest>> FindAsync(
    Guid? lineId, Guid? operatorId, Guid? techId,
    ReinspectionStatus? status,
    CancellationToken ct = default);
    Task AddAsync(ReinspectionRequest request, CancellationToken ct = default);
    void Update(ReinspectionRequest request);
}
