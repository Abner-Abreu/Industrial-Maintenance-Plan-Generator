using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.Validations;
using IndustrialPlanGenerator.Web.Client.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.PlanReviewService;

/// <summary>
/// In-memory fake implementation of <see cref="IPlanReviewService"/> for UI
/// development without a seeded database. It returns a small set of hardcoded
/// plans and keeps validated ones in memory so the review flow can be walked
/// end to end (the validated plan leaves the pending queue).
/// <para>State lives only for the browser session; refreshing the page resets it.</para>
/// </summary>
public class MockPlanReviewService : IPlanReviewService
{
    // Line ids created by the database seeder, so the line-name lookup in
    // PlanList resolves real names for the mocked plans.
    private static readonly Guid Line1 = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly Guid Line2 = Guid.Parse("22222222-3333-4444-5555-666666666666");

    private static readonly Guid TechId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    // In-memory queue: validating a plan actually removes it, so the demo
    // behaves like the real flow (the reviewed plan leaves the list).
    private readonly List<PlanDto> _plans = new()
    {
        new(Guid.Parse("a0000000-0000-0000-0000-000000000001"), Line1,
            TechId, new DateOnly(2026, 12, 1), PlanStatus.Generated, true),
        new(Guid.Parse("a0000000-0000-0000-0000-000000000002"), Line2,
            TechId, new DateOnly(2026, 12, 3), PlanStatus.Generated, false),
    };

    private readonly List<ValidationDto> _validations = new();

    /// <inheritdoc />
    public Task<ServiceResult<List<PlanDto>>> GetPendingPlansAsync()
    {
        return Task.FromResult(ServiceResult<List<PlanDto>>.Success(_plans.ToList()));
    }

    /// <inheritdoc />
    public Task<ServiceResult<PlanViewDto>> GetPlanByIdAsync(Guid id)
    {
        var plan = _plans.FirstOrDefault(p => p.id == id);

        if (plan is null)
        {
            return Task.FromResult(ServiceResult<PlanViewDto>.Failure("Plan not found."));
        }

        var view = new PlanViewDto(
            plan,
            new PlanParametersDto(0.5, 0.3, 0.2, 12, 0.8),
            new List<PlanTasksinOrderDto>
            {
                new(1, new PlanTaskDto(Guid.NewGuid(), "Inspect conveyor belt alignment",
                    MaintenanceType.Preventive, Criticality.High, Line1)),
                new(2, new PlanTaskDto(Guid.NewGuid(), "Replace hydraulic oil",
                    MaintenanceType.Corrective, Criticality.Medium, Line2)),
                new(3, new PlanTaskDto(Guid.NewGuid(), "Calibrate pressure sensor",
                    MaintenanceType.Predictive, Criticality.Low, Line1)),
            },
            Validation: null);

        return Task.FromResult(ServiceResult<PlanViewDto>.Success(view));
    }

    /// <inheritdoc />
    public Task<ServiceResult<ValidationDto>> ValidatePlanAsync(Guid planId, ValidCreateDto request)
    {
        var plan = _plans.FirstOrDefault(p => p.id == planId);

        if (plan is null)
        {
            return Task.FromResult(ServiceResult<ValidationDto>.Failure("Plan not found."));
        }

        var validation = new ValidationDto(
            Guid.NewGuid(), planId, TechId,
            DateOnly.FromDateTime(DateTime.Today),
            request.Comments ?? string.Empty,
            request.Result);

        _validations.Add(validation);
        _plans.RemoveAll(p => p.id == planId);

        return Task.FromResult(ServiceResult<ValidationDto>.Success(validation));
    }

    /// <inheritdoc />
    public Task<ServiceResult<List<ValidationDto>>> GetValidationsAsync(Guid? reviewerId, ValidationResult? result, DateOnly? date)
    {
        return Task.FromResult(ServiceResult<List<ValidationDto>>.Success(_validations.ToList()));
    }
}
