using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Web.Client.Components.Table;
using IndustrialPlanGenerator.Web.Client.Models;
using IndustrialPlanGenerator.Web.Client.Services.LinePlansService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.LinePlansService;

/// <summary>
/// In-memory implementation of <see cref="ILinePlansService"/> for UI development
/// without a seeded database. It returns demo lines, plans and traceability chains,
/// and a fixed PDF for the table export, with optional simulated latency.
/// </summary>
public sealed class MockLinePlansService : ILinePlansService
{
    private static readonly LineSummaryDto Packaging = new(Id(1), "Packaging line", "Bottling and packing", 2);
    private static readonly LineSummaryDto Assembly = new(Id(2), "Assembly line", "Component assembly", 2);

    private static readonly IReadOnlyList<LineSummaryDto> Lines = [Packaging, Assembly];

    private static readonly Guid ConveyorId = Id(11);
    private static readonly Guid PackingUnitId = Id(12);
    private static readonly Guid RobotCellId = Id(21);
    private static readonly Guid PressingStationId = Id(22);

    private static readonly Guid LauraId = Id(101);
    private static readonly Guid CarlosId = Id(102);
    private static readonly Guid MartaId = Id(103);
    private static readonly Guid JuanId = Id(201);
    private static readonly Guid AnaId = Id(202);
    private static readonly Guid SofiaId = Id(301);

    private static readonly IReadOnlyDictionary<Guid, string> UserNames = new Dictionary<Guid, string>
    {
        [LauraId] = "Laura Perez",
        [CarlosId] = "Carlos Diaz",
        [MartaId] = "Marta Gomez",
        [JuanId] = "Juan Rodriguez",
        [AnaId] = "Ana Suarez",
        [SofiaId] = "Sofia Ruiz"
    };

    // Demo plans cover every stage of the chain: approved and rejected plans,
    // pending executions, pending and in-progress reinspections, and a plan
    // without assignments or parameters.
    private static readonly IReadOnlyList<MockPlan> Plans =
    [
        ApprovedPackagingPlan(),
        PendingPackagingPlan(),
        RejectedPackagingPlan(),
        InProgressAssemblyPlan(),
        ApprovedAssemblyPlan()
    ];

    // Minimal one-page PDF returned by the mock.
    private const string DemoPdfBase64 =
        "JVBERi0xLjQKMSAwIG9iago8PCAvVHlwZSAvQ2F0YWxvZyAvUGFnZXMgMiAwIFIgPj4KZW5kb2JqCjIg" +
        "MCBvYmoKPDwgL1R5cGUgL1BhZ2VzIC9LaWRzIFszIDAgUl0gL0NvdW50IDEgPj4KZW5kb2JqCjMgMCBv" +
        "YmoKPDwgL1R5cGUgL1BhZ2UgL1BhcmVudCAyIDAgUiAvTWVkaWFCb3ggWzAgMCA2MTIgNzkyXSAvQ29u" +
        "dGVudHMgNCAwIFIgL1Jlc291cmNlcyA8PCAvRm9udCA8PCAvRjEgNSAwIFIgPj4gPj4gPj4KZW5kb2Jq" +
        "CjQgMCBvYmoKPDwgL0xlbmd0aCA1MyA+PgpzdHJlYW0KQlQgL0YxIDE4IFRmIDcyIDcyMCBUZCAoTGlu" +
        "ZSBQbGFucyAtIERlbW8gUERGKSBUaiBFVAplbmRzdHJlYW0KZW5kb2JqCjUgMCBvYmoKPDwgL1R5cGUg" +
        "L0ZvbnQgL1N1YnR5cGUgL1R5cGUxIC9CYXNlRm9udCAvSGVsdmV0aWNhID4+CmVuZG9iagp4cmVmCjAg" +
        "NgowMDAwMDAwMDAwIDY1NTM1IGYgCjAwMDAwMDAwMDkgMDAwMDAgbiAKMDAwMDAwMDA1OCAwMDAwMCBu" +
        "IAowMDAwMDAwMTE1IDAwMDAwIG4gCjAwMDAwMDAyNDEgMDAwMDAgbiAKMDAwMDAwMDM0MyAwMDAwMCBu" +
        "IAp0cmFpbGVyCjw8IC9TaXplIDYgL1Jvb3QgMSAwIFIgPj4Kc3RhcnR4cmVmCjQxMwolJUVPRgo=";

    private readonly TimeSpan _delay;

    /// <param name="delay">Simulated latency; 300 ms by default.</param>
    public MockLinePlansService(TimeSpan? delay = null)
    {
        _delay = delay ?? TimeSpan.FromMilliseconds(300);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<LinePlansView>> GetLinePlansAsync(
        Guid? lineId = null, CancellationToken ct = default)
    {
        await Task.Delay(_delay, ct);

        var selectedLineId = lineId ?? Lines[0].Id;
        var plans = Plans
            .Where(plan => plan.Item.LineId == selectedLineId)
            .OrderByDescending(plan => plan.Item.CreationDate)
            .Select(plan => plan.Item)
            .ToList();

        return ServiceResult<LinePlansView>.Success(
            new LinePlansView(Lines, selectedLineId, plans));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PlanDetailView>> GetPlanDetailAsync(
        Guid planId, CancellationToken ct = default)
    {
        await Task.Delay(_delay, ct);

        var plan = Plans.FirstOrDefault(candidate => candidate.Item.Id == planId);
        if (plan is null)
        {
            return ServiceResult<PlanDetailView>.Failure("Plan not found.");
        }

        var item = plan.Item;

        return ServiceResult<PlanDetailView>.Success(new PlanDetailView(
            item.Id,
            item.LineId,
            LineName(item.LineId),
            item.CreatorId,
            item.CreatorName,
            item.CreationDate,
            item.Status,
            item.AllCriteriaMet,
            item.Parameters,
            plan.Tasks));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PlanTraceabilityView>> GetPlanTraceabilityAsync(
        Guid planId, CancellationToken ct = default)
    {
        await Task.Delay(_delay, ct);

        var plan = Plans.FirstOrDefault(candidate => candidate.Item.Id == planId);
        if (plan is null)
        {
            return ServiceResult<PlanTraceabilityView>.Failure("Plan not found.");
        }

        var item = plan.Item;

        return ServiceResult<PlanTraceabilityView>.Success(new PlanTraceabilityView(
            item.Id, item.LineId, LineName(item.LineId), plan.Rows));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<byte[]>> ExportTablePdfAsync(
        TableSnapshot snapshot, string title, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        await Task.Delay(_delay, ct);

        // Fixed PDF returned by the mock; the real exporter uses the snapshot and title.
        return ServiceResult<byte[]>.Success(Convert.FromBase64String(DemoPdfBase64));
    }

    // ------------------------------ Demo plans ------------------------------

    private static MockPlan ApprovedPackagingPlan()
    {
        var plan = Plan(
            1001, Packaging, LauraId, new DateOnly(2026, 12, 1), PlanStatus.Validated, true,
            new PlanParametersDto(0.5, 0.3, 0.2, 2, 1.0));
        var task1 = PlanTask(1, 2001, "Inspect conveyor belt alignment",
            MaintenanceType.Preventive, Criticality.High, ConveyorId, "Conveyor");
        var task2 = PlanTask(2, 2002, "Calibrate filling nozzle",
            MaintenanceType.Predictive, Criticality.Medium, PackingUnitId, "Packing unit");

        var stage = Stage(plan);
        var validation = Validation(
            6001, new DateOnly(2026, 12, 10), ValidationResult.Approved, SofiaId,
            "All acceptance criteria verified against the production checklist.");
        var assignment = Assignment(3001, JuanId, new DateOnly(2026, 12, 2));
        var execution1 = Execution(
            4001, new DateOnly(2026, 12, 3), false, "Measured belt offset exceeds tolerance.");
        var execution2 = Execution(4002, new DateOnly(2026, 12, 3), true);
        var reinspection = Reinspection(
            5001, new DateOnly(2026, 12, 4), ReinspectionStatus.Completed, MartaId,
            "Belt realigned and verified.", new DateOnly(2026, 12, 5));

        PlanTraceabilityRow[] rows =
        [
            Row(task1, stage, assignment, execution1, reinspection, validation),
            Row(task2, stage, assignment, execution2, validation: validation)
        ];

        return new MockPlan(plan, [task1, task2], rows);
    }

    private static MockPlan PendingPackagingPlan()
    {
        // Parameters are null to exercise the missing-parameters display.
        var plan = Plan(
            1002, Packaging, CarlosId, new DateOnly(2026, 12, 8), PlanStatus.Generated, false,
            null);
        var task1 = PlanTask(1, 2003, "Lubricate conveyor bearings",
            MaintenanceType.Preventive, Criticality.Medium, ConveyorId, "Conveyor");
        var task2 = PlanTask(2, 2004, "Replace filling valve seal",
            MaintenanceType.Corrective, Criticality.High, PackingUnitId, "Packing unit");

        var stage = Stage(plan);
        var firstAssignment = Assignment(3002, AnaId, new DateOnly(2026, 12, 9));
        var secondAssignment = Assignment(3003, JuanId, new DateOnly(2026, 12, 11));
        var execution = Execution(
            4003, new DateOnly(2026, 12, 10), false, "Grease leak after lubrication.");
        var reinspection = Reinspection(5002, new DateOnly(2026, 12, 11), ReinspectionStatus.Pending);

        PlanTraceabilityRow[] rows =
        [
            Row(task1, stage, firstAssignment, execution, reinspection),
            Row(task2, stage, firstAssignment),
            Row(task1, stage, secondAssignment),
            Row(task2, stage, secondAssignment)
        ];

        return new MockPlan(plan, [task1, task2], rows);
    }

    private static MockPlan RejectedPackagingPlan()
    {
        // Plan without assignments: each task stays traceable on its own.
        var plan = Plan(
            1003, Packaging, LauraId, new DateOnly(2026, 11, 20), PlanStatus.Rejected, true,
            new PlanParametersDto(0.7, 0.2, 0.1, 2, 1.0));
        var task1 = PlanTask(1, 2005, "Clean optical inspection sensors",
            MaintenanceType.Preventive, Criticality.Low, PackingUnitId, "Packing unit");
        var task2 = PlanTask(2, 2006, "Check emergency stop circuit",
            MaintenanceType.Preventive, Criticality.High, ConveyorId, "Conveyor");

        var stage = Stage(plan);
        var validation = Validation(
            6002, new DateOnly(2026, 11, 22), ValidationResult.Rejected, SofiaId,
            "Second task lacks a preventive interval; regenerate the plan.");

        PlanTraceabilityRow[] rows =
        [
            Row(task1, stage, validation: validation),
            Row(task2, stage, validation: validation)
        ];

        return new MockPlan(plan, [task1, task2], rows);
    }

    private static MockPlan InProgressAssemblyPlan()
    {
        var plan = Plan(
            1004, Assembly, CarlosId, new DateOnly(2026, 12, 3), PlanStatus.Generated, true,
            new PlanParametersDto(0.5, 0.25, 0.25, 2, 1.0));
        var task1 = PlanTask(1, 2007, "Check robot gripper pressure",
            MaintenanceType.Preventive, Criticality.High, RobotCellId, "Robot cell");
        var task2 = PlanTask(2, 2008, "Tighten pressing die bolts",
            MaintenanceType.Preventive, Criticality.Medium, PressingStationId, "Pressing station");

        var stage = Stage(plan);
        var firstAssignment = Assignment(3004, JuanId, new DateOnly(2026, 12, 4));
        var secondAssignment = Assignment(3005, AnaId, new DateOnly(2026, 12, 6));
        var execution1 = Execution(
            4004, new DateOnly(2026, 12, 5), false, "Gripper pressure below minimum.");
        var execution2 = Execution(
            4005, new DateOnly(2026, 12, 5), true, "Bolts torqued to specification.");
        var reinspection = Reinspection(
            5003, new DateOnly(2026, 12, 6), ReinspectionStatus.InProgress, MartaId);

        PlanTraceabilityRow[] rows =
        [
            Row(task1, stage, firstAssignment, execution1, reinspection),
            Row(task2, stage, firstAssignment, execution2),
            Row(task1, stage, secondAssignment),
            Row(task2, stage, secondAssignment)
        ];

        return new MockPlan(plan, [task1, task2], rows);
    }

    private static MockPlan ApprovedAssemblyPlan()
    {
        var plan = Plan(
            1005, Assembly, LauraId, new DateOnly(2026, 12, 2), PlanStatus.Validated, true,
            new PlanParametersDto(0.6, 0.2, 0.2, 2, 1.0));
        var task1 = PlanTask(1, 2009, "Test safety light curtain",
            MaintenanceType.Preventive, Criticality.High, PressingStationId, "Pressing station");
        var task2 = PlanTask(2, 2010, "Inspect pneumatic hoses",
            MaintenanceType.Predictive, Criticality.Medium, RobotCellId, "Robot cell");

        var stage = Stage(plan);
        var validation = Validation(
            6003, new DateOnly(2026, 12, 9), ValidationResult.Approved, SofiaId, string.Empty);
        var assignment = Assignment(3006, AnaId, new DateOnly(2026, 12, 4));
        var execution1 = Execution(4006, new DateOnly(2026, 12, 4), true);
        var execution2 = Execution(
            4007, new DateOnly(2026, 12, 5), true, "One hose replaced preventively.");

        PlanTraceabilityRow[] rows =
        [
            Row(task1, stage, assignment, execution1, validation: validation),
            Row(task2, stage, assignment, execution2, validation: validation)
        ];

        return new MockPlan(plan, [task1, task2], rows);
    }

    // ------------------------------ Builders ------------------------------

    private static PlanListItem Plan(
        int number, LineSummaryDto line, Guid creatorId, DateOnly creationDate,
        PlanStatus status, bool allCriteriaMet, PlanParametersDto? parameters) =>
        new(Id(number), line.Id, creatorId, UserName(creatorId), creationDate, status,
            allCriteriaMet, parameters);

    private static PlanTaskItem PlanTask(
        int order, int number, string description, MaintenanceType type, Criticality criticality,
        Guid systemId, string systemName) =>
        new(order, Id(number), description, type, criticality, systemId, systemName);

    private static PlanTraceabilityPlan Stage(PlanListItem plan) =>
        new(plan.Id, plan.CreationDate, plan.CreatorName, plan.Status);

    private static PlanTraceabilityAssignment Assignment(int number, Guid operatorId, DateOnly date) =>
        new(Id(number), operatorId, UserName(operatorId), date);

    private static PlanTraceabilityExecution Execution(
        int number, DateOnly date, bool compliance, string? comments = null) =>
        new(Id(number), date, compliance, comments);

    private static PlanTraceabilityReinspection Reinspection(
        int number, DateOnly date, ReinspectionStatus status, Guid? technicianId = null,
        string? manualResult = null, DateOnly? resultDate = null) =>
        new(
            Id(number),
            date,
            status,
            technicianId,
            technicianId is { } id ? UserName(id) : null,
            manualResult,
            resultDate);

    private static PlanTraceabilityValidation Validation(
        int number, DateOnly date, ValidationResult result, Guid reviewerId, string comments) =>
        new(Id(number), date, result, reviewerId, UserName(reviewerId), comments);

    private static PlanTraceabilityRow Row(
        PlanTaskItem task, PlanTraceabilityPlan plan,
        PlanTraceabilityAssignment? assignment = null,
        PlanTraceabilityExecution? execution = null,
        PlanTraceabilityReinspection? reinspection = null,
        PlanTraceabilityValidation? validation = null) =>
        new(task, plan, assignment, execution, reinspection, validation);

    private static string LineName(Guid lineId) =>
        Lines.FirstOrDefault(line => line.Id == lineId)?.Name
        ?? $"Line {lineId.ToString()[..8]}";

    private static string UserName(Guid userId) =>
        UserNames.TryGetValue(userId, out var name)
            ? name
            : $"User {userId.ToString()[..8]}";

    private static Guid Id(int number) => new($"{number:x8}-0000-4000-8000-000000000000");

    private sealed record MockPlan(
        PlanListItem Item,
        IReadOnlyList<PlanTaskItem> Tasks,
        IReadOnlyList<PlanTraceabilityRow> Rows);
}
