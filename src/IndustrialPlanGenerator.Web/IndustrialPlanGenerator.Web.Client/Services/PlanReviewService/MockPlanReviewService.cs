using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.Validations;
using IndustrialPlanGenerator.Web.Client.Components.Table;
using IndustrialPlanGenerator.Web.Client.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.PlanReviewService;

/// <summary>
/// In-memory implementation of <see cref="IPlanReviewService"/> for UI
/// development without a seeded database. It returns demo plans and
/// validations and keeps state for the browser session.
/// </summary>
public class MockPlanReviewService : IPlanReviewService
{
    // Line ids match the database seeder.
    private static readonly Guid Line1 = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly Guid Line2 = Guid.Parse("22222222-3333-4444-5555-666666666666");

    private static readonly Guid TechId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    // Demo reviewers for the seeded validations. The first id matches the
    // Plant Manager created by the database seeder; the other two are demo ids.
    private static readonly Guid Reviewer1 = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid Reviewer2 = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid Reviewer3 = Guid.Parse("77777777-7777-7777-7777-777777777777");

    // Display names returned by the mock.
    private static readonly IReadOnlyDictionary<Guid, string> LineNames =
        new Dictionary<Guid, string>
        {
            [Line1] = "Line A - Assembly",
            [Line2] = "Line B - Packaging"
        };

    private static readonly IReadOnlyDictionary<Guid, string> UserNames =
        new Dictionary<Guid, string>
        {
            [TechId] = "technician",
            [Reviewer1] = "plantmanager",
            [Reviewer2] = "Demo Reviewer 2",
            [Reviewer3] = "Demo Reviewer 3"
        };

    // Minimal one-page PDF returned by the mock.
    private const string DemoPdfBase64 =
        "JVBERi0xLjQKMSAwIG9iago8PCAvVHlwZSAvQ2F0YWxvZyAvUGFnZXMgMiAwIFIgPj4KZW5kb2JqCjIgMCBvYmoKPDwgL1R5cGUg" +
        "L1BhZ2VzIC9LaWRzIFszIDAgUl0gL0NvdW50IDEgPj4KZW5kb2JqCjMgMCBvYmoKPDwgL1R5cGUgL1BhZ2UgL1BhcmVudCAyIDAg" +
        "UiAvTWVkaWFCb3ggWzAgMCA2MTIgNzkyXSAvQ29udGVudHMgNCAwIFIgL1Jlc291cmNlcyA8PCAvRm9udCA8PCAvRjEgNSAwIFIg" +
        "Pj4gPj4gPj4KZW5kb2JqCjQgMCBvYmoKPDwgL0xlbmd0aCA1MyA+PgpzdHJlYW0KQlQgL0YxIDE4IFRmIDcyIDcyMCBUZCAoUGxh" +
        "biBSZXZpZXcgLSBEZW1vIFBERikgVGogRVQKZW5kc3RyZWFtCmVuZG9iago1IDAgb2JqCjw8IC9UeXBlIC9Gb250IC9TdWJ0eXBl" +
        "IC9UeXBlMSAvQmFzZUZvbnQgL0hlbHZldGljYSA+PgplbmRvYmoKeHJlZgowIDYKMDAwMDAwMDAwMCA2NTUzNSBmIAowMDAwMDAw" +
        "MDA5IDAwMDAwIG4gCjAwMDAwMDAwNTggMDAwMDAgbiAKMDAwMDAwMDExNSAwMDAwMCBuIAowMDAwMDAwMjQxIDAwMDAwIG4gCjAw" +
        "MDAwMDAzNDQgMDAwMDAgbiAKdHJhaWxlcgo8PCAvU2l6ZSA2IC9Sb290IDEgMCBSID4+CnN0YXJ0eHJlZgo0MTQKJSVFT0YK";

    // In-memory queue: validating a plan removes it from the list. Plan ids
    // differ in their first characters so the shortened ids stay distinct.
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

    // Seeded history. Results, dates and comment lengths vary to cover every
    // column, including empty observations.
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
    public Task<ServiceResult<PendingPlansView>> GetPendingPlansAsync()
    {
        var plans = _plans.ToList();
        var lineNames = plans
            .Select(plan => plan.lineId)
            .Distinct()
            .ToDictionary(lineId => lineId, LineName);

        return Task.FromResult(ServiceResult<PendingPlansView>.Success(
            new PendingPlansView(plans, lineNames)));
    }

    /// <inheritdoc />
    public Task<ServiceResult<PlanDetailView>> GetPlanDetailAsync(Guid id)
    {
        var plan = _plans.FirstOrDefault(p => p.id == id);

        if (plan is null)
        {
            return Task.FromResult(ServiceResult<PlanDetailView>.Failure("Plan not found."));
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

        return Task.FromResult(ServiceResult<PlanDetailView>.Success(
            new PlanDetailView(view, LineName(plan.lineId), UserName(plan.techId))));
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
    public Task<ServiceResult<ValidationHistoryView>> GetValidationsAsync(
        Guid? reviewerId, ValidationResult? result, DateOnly? date)
    {
        // Start with the full list
        var query = _validations.AsEnumerable();

        // Filter by reviewer (RF-19).
        if (reviewerId.HasValue)
        {
            query = query.Where(v => v.planManagerId == reviewerId.Value);
        }

        // Filter by result if requested.
        if (result.HasValue)
        {
            query = query.Where(v => v.result == result.Value);
        }

        // Filter by exact date if requested.
        if (date.HasValue)
        {
            query = query.Where(v => v.validationDate == date.Value);
        }

        var validations = query.ToList();
        var reviewerNames = validations
            .Select(validation => validation.planManagerId)
            .Distinct()
            .ToDictionary(reviewer => reviewer, UserName);

        return Task.FromResult(ServiceResult<ValidationHistoryView>.Success(
            new ValidationHistoryView(validations, reviewerNames)));
    }

    /// <summary>Returns the demo line name, or the shortened id.</summary>
    private static string LineName(Guid lineId) =>
        LineNames.TryGetValue(lineId, out var name) ? name : $"Line {lineId.ToString()[..8]}";

    /// <summary>Returns the demo user name, or the shortened id.</summary>
    private static string UserName(Guid userId) =>
        UserNames.TryGetValue(userId, out var name) ? name : $"User {userId.ToString()[..8]}";

    /// <inheritdoc />
    public Task<ServiceResult<byte[]>> ExportTablePdfAsync(TableSnapshot snapshot, string title)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        // Fixed PDF returned by the mock.
        return Task.FromResult(ServiceResult<byte[]>.Success(
            Convert.FromBase64String(DemoPdfBase64)));
    }
}
