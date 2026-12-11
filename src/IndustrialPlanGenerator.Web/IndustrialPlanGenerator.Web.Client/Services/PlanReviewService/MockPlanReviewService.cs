using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.Validations;
using IndustrialPlanGenerator.Web.Client.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.PlanReviewService;

/// <summary>
/// In-memory fake implementation of <see cref="IPlanReviewService"/> for UI
/// development without a seeded database. It returns a demo dataset of
/// hardcoded plans and keeps validated ones in memory so the review flow can
/// be walked end to end (the validated plan leaves the pending queue). A few
/// historical validations are seeded as well, so the validated-plans list has
/// data to display without validating plans first.
/// <para>State lives only for the browser session; refreshing the page resets it.</para>
/// </summary>
public class MockPlanReviewService : IPlanReviewService
{
    // Line ids created by the database seeder, so the line-name lookup in
    // PlanList resolves real names for the mocked plans.
    private static readonly Guid Line1 = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly Guid Line2 = Guid.Parse("22222222-3333-4444-5555-666666666666");

    private static readonly Guid TechId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    // Demo reviewer ids for the seeded validations. They simulate several Plant
    // Managers so the validated-plans list shows history from different
    // reviewers. The first id matches the Plant Manager user created by the
    // database seeder; the other two are demo-only until the reviewers endpoint
    // is available.
    private static readonly Guid Reviewer1 = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid Reviewer2 = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid Reviewer3 = Guid.Parse("77777777-7777-7777-7777-777777777777");

    // In-memory queue: validating a plan actually removes it, so the demo
    // behaves like the real flow (the reviewed plan leaves the list). Plan ids
    // differ in their first characters so the short ids shown in the UI stay
    // visually distinct.
    private readonly List<PlanDto> _plans = new()
    {
        new(Guid.Parse("a0000001-0000-0000-0000-000000000001"), Line1,
            TechId, new DateOnly(2026, 12, 1), PlanStatus.Generated, true),
        new(Guid.Parse("a0000002-0000-0000-0000-000000000002"), Line2,
            TechId, new DateOnly(2026, 12, 2), PlanStatus.Generated, false),
        new(Guid.Parse("a0000003-0000-0000-0000-000000000003"), Line1,
            TechId, new DateOnly(2026, 12, 3), PlanStatus.Generated, false),
        new(Guid.Parse("a0000004-0000-0000-0000-000000000004"), Line2,
            TechId, new DateOnly(2026, 12, 4), PlanStatus.Generated, true),
        new(Guid.Parse("a0000005-0000-0000-0000-000000000005"), Line1,
            TechId, new DateOnly(2026, 12, 5), PlanStatus.Generated, true),
        new(Guid.Parse("a0000006-0000-0000-0000-000000000006"), Line2,
            TechId, new DateOnly(2026, 12, 6), PlanStatus.Generated, false),
    };

    // Seeded history so the validated-plans list shows data on first load.
    // Results, dates and comment lengths vary on purpose: they exercise the
    // sorting of every column, including empty observations.
    private readonly List<ValidationDto> _validations =
    [
        new(Guid.NewGuid(), Guid.Parse("b0000001-0000-0000-0000-000000000001"), Reviewer1,
            new DateOnly(2026, 12, 2), "All acceptance criteria verified against the production checklist.",
            ValidationResult.Approved),
        new(Guid.NewGuid(), Guid.Parse("b0000002-0000-0000-0000-000000000002"), Reviewer2,
            new DateOnly(2026, 12, 4), "Task 3 exceeds the changeover window; regenerate with adjusted intervals.",
            ValidationResult.Rejected),
        new(Guid.NewGuid(), Guid.Parse("b0000003-0000-0000-0000-000000000003"), Reviewer1,
            new DateOnly(2026, 12, 5), string.Empty,
            ValidationResult.Approved),
        new(Guid.NewGuid(), Guid.Parse("b0000004-0000-0000-0000-000000000004"), Reviewer3,
            new DateOnly(2026, 12, 8), "Missing predictive task for the pressure sensor.",
            ValidationResult.Rejected),
        new(Guid.NewGuid(), Guid.Parse("b0000005-0000-0000-0000-000000000005"), Reviewer2,
            new DateOnly(2026, 12, 10), "Reviewed and approved without observations.",
            ValidationResult.Approved),
    ];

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
            Guid.NewGuid(), planId, Reviewer1,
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
        // Start with the full list
        var query = _validations.AsEnumerable();

        // Filter by reviewer (RF-19): only the validations made by the given reviewer
        if (reviewerId.HasValue)
        {
            query = query.Where(v => v.planManagerId == reviewerId.Value);
        }

        // Filter by result (approved / rejected) if requested
        if (result.HasValue)
        {
            query = query.Where(v => v.result == result.Value);
        }

        // Filter by exact date if requested
        if (date.HasValue)
        {
            query = query.Where(v => v.validationDate == date.Value);
        }

        return Task.FromResult(ServiceResult<List<ValidationDto>>.Success(query.ToList()));
    }
}
