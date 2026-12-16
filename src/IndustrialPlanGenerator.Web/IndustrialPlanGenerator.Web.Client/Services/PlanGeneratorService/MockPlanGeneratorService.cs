using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Web.Client.Models;
using IndustrialPlanGenerator.Web.Client.Services.PlanGeneratorService.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.PlanGeneratorService;

/// <summary>
/// In-memory implementation of <see cref="IPlanGeneratorService"/> for UI development
/// without seeded tasks and systems.
/// <para>
/// It mirrors the backend rules closely: the same greedy type-and-coverage selection,
/// the same criticality-priority strategy and the same criteria verdict (task count,
/// minimum criticality and system coverage). This keeps the preview realistic while
/// the real endpoints are unavailable.
/// </para>
/// </summary>
public sealed class MockPlanGeneratorService : IPlanGeneratorService
{
    private const int LatencyMs = 300;

    // Demo technician returned as the creator of the plans.
    private static readonly Guid TechnicianId = Id(900);

    private static readonly IReadOnlyList<DemoLine> Lines =
    [
        CreateAssemblyLine(),
        CreatePackagingLine()
    ];

    /// <inheritdoc />
    public async Task<ServiceResult<IReadOnlyList<LineSummaryDto>>> GetLinesAsync(
        CancellationToken ct = default)
    {
        await DelayAsync(ct);

        IReadOnlyList<LineSummaryDto> lines = Lines
            .Select(line => new LineSummaryDto(
                line.Id, line.Name, line.Process, line.Systems.Count))
            .ToList();

        return ServiceResult<IReadOnlyList<LineSummaryDto>>.Success(lines);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<LineContext>> GetLineContextAsync(
        Guid lineId, CancellationToken ct = default)
    {
        await DelayAsync(ct);

        if (lineId == Guid.Empty)
        {
            return ServiceResult<LineContext>.Failure("Select a line first.");
        }

        var line = FindLine(lineId);
        if (line is null)
        {
            return ServiceResult<LineContext>.Failure("Line not found.");
        }

        var tasks = line.Tasks
            .Select(task => ToGeneratorTask(line, task))
            .ToList();

        return ServiceResult<LineContext>.Success(new LineContext(tasks, line.Systems));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PlanPreview>> PreviewAsync(
        PlanGenerationRequest request, CancellationToken ct = default)
    {
        await DelayAsync(ct);

        var error = Validate(request);
        if (error is not null)
        {
            return ServiceResult<PlanPreview>.Failure(error);
        }

        var line = FindLine(request.LineId);
        if (line is null)
        {
            return ServiceResult<PlanPreview>.Failure("Line not found.");
        }

        if (line.Tasks.Count == 0)
        {
            return ServiceResult<PlanPreview>.Failure(
                "The line has no tasks to generate a plan from.");
        }

        return ServiceResult<PlanPreview>.Success(BuildPreview(line, request));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PlanDto>> CreateAsync(
        PlanGenerationRequest request, CancellationToken ct = default)
    {
        await DelayAsync(ct);

        var error = Validate(request);
        if (error is not null)
        {
            return ServiceResult<PlanDto>.Failure(error);
        }

        var line = FindLine(request.LineId);
        if (line is null)
        {
            return ServiceResult<PlanDto>.Failure("Line not found.");
        }

        if (line.Tasks.Count == 0)
        {
            return ServiceResult<PlanDto>.Failure(
                "The line has no tasks to generate a plan from.");
        }

        var preview = BuildPreview(line, request);

        // The mock has no persistence: it returns the plan the API would have stored.
        var plan = new PlanDto(
            Guid.NewGuid(),
            line.Id,
            TechnicianId,
            DateOnly.FromDateTime(DateTime.Today),
            PlanStatus.Generated,
            preview.Criteria.AllCriteriaMet);

        return ServiceResult<PlanDto>.Success(plan);
    }

    /// <summary>Validates the same request rules the real service checks before calling the API.</summary>
    private static string? Validate(PlanGenerationRequest request)
    {
        if (request.LineId == Guid.Empty)
        {
            return "Select a line before generating a plan.";
        }

        if (!request.Parameters.IsValid)
        {
            return "Check the parameters: proportions must add up to 100%, " +
                   "the number of tasks must be positive and coverage must be between 0 and 100%.";
        }

        return null;
    }

    /// <summary>
    /// Runs the selection and builds the preview exactly as the page would receive it
    /// from PLN-1, so the UI can be developed against the mock.
    /// </summary>
    private static PlanPreview BuildPreview(DemoLine line, PlanGenerationRequest request)
    {
        // A non-empty checked-task list restricts the candidate pool, as in the API.
        IReadOnlyList<DemoTask> candidates = line.Tasks;
        if (request.SelectedTasks.Count > 0)
        {
            var checkedIds = request.SelectedTasks.Select(task => task.Id).ToHashSet();
            candidates = line.Tasks.Where(task => checkedIds.Contains(task.Id)).ToList();
        }

        var selected = request.Strategy == GenerationStrategy.CriticalityPriority
            ? SelectByCriticality(candidates, request.Parameters.TotalTasks)
            : SelectByTypeAndCoverage(candidates, request.Parameters);

        var criteria = BuildCriteria(line, selected, request.Parameters);

        var previewTasks = selected
            .Select((task, index) => new PreviewTask(
                index + 1,
                task.Id,
                task.Description,
                task.Type,
                task.Criticality,
                task.SystemId,
                ResolveSystemName(line, task.SystemId)))
            .ToList();

        return new PlanPreview(previewTasks, criteria);
    }

    /// <summary>
    /// Greedy selection used by the backend's <c>TypeAndCoverage</c> strategy: at every
    /// step it picks the type furthest below its requested proportion, then prefers a
    /// system that is not covered yet, then the most critical task.
    /// </summary>
    private static List<DemoTask> SelectByTypeAndCoverage(
        IReadOnlyList<DemoTask> candidates, GenerationParameters parameters)
    {
        var remaining = candidates.ToList();
        var selected = new List<DemoTask>();
        var coveredSystems = new HashSet<Guid>();
        var typeCounts = EmptyTypeCounts();

        while (selected.Count < parameters.TotalTasks && remaining.Count > 0)
        {
            var next = remaining
                .OrderByDescending(task => TypeDeficit(
                    task.Type, typeCounts, parameters, selected.Count))
                .ThenByDescending(task => coveredSystems.Contains(task.SystemId) ? 0 : 1)
                .ThenByDescending(task => task.Criticality)
                .ThenBy(task => task.Id)
                .First();

            remaining.Remove(next);
            selected.Add(next);
            coveredSystems.Add(next.SystemId);
            typeCounts[next.Type]++;
        }

        return selected;
    }

    /// <summary>Selection used by the backend's <c>CriticalityPriority</c> strategy.</summary>
    private static List<DemoTask> SelectByCriticality(
        IReadOnlyList<DemoTask> candidates, int totalTasks) =>
        candidates
            .OrderByDescending(task => task.Criticality)
            .ThenBy(task => task.Id)
            .Take(totalTasks)
            .ToList();

    /// <summary>Difference between the requested proportion of a type and the current one.</summary>
    private static double TypeDeficit(
        MaintenanceType type,
        IReadOnlyDictionary<MaintenanceType, int> counts,
        GenerationParameters parameters,
        int totalSelected)
    {
        var desired = type switch
        {
            MaintenanceType.Preventive => parameters.PreventivePercent / 100.0,
            MaintenanceType.Corrective => parameters.CorrectivePercent / 100.0,
            MaintenanceType.Predictive => parameters.PredictivePercent / 100.0,
            _ => 0
        };

        return totalSelected == 0 ? desired : desired - (double)counts[type] / totalSelected;
    }

    /// <summary>
    /// Same verdict as the backend: insufficient tasks, minimum criticality and system
    /// coverage. The achieved values are included so the page can show requested vs achieved.
    /// </summary>
    private static PreviewCriteria BuildCriteria(
        DemoLine line, IReadOnlyList<DemoTask> selected, GenerationParameters parameters)
    {
        var typeCounts = EmptyTypeCounts();
        foreach (var task in selected)
        {
            typeCounts[task.Type]++;
        }

        var coveredSystems = selected.Select(task => task.SystemId).Distinct().Count();
        var coverage = line.Systems.Count > 0
            ? (double)coveredSystems / line.Systems.Count
            : 0;

        return new PreviewCriteria(
            InsufficientTasks: selected.Count < parameters.TotalTasks,
            MinCriticalityMet: selected.All(task => task.Criticality >= parameters.MinCriticality),
            MinSystemCoverageMet: line.Systems.Count > 0 &&
                                  coverage >= parameters.SystemCoveragePercent / 100.0,
            TotalTasks: selected.Count,
            SystemCoveragePercent: coverage * 100,
            TypeCounts: typeCounts);
    }

    private static Dictionary<MaintenanceType, int> EmptyTypeCounts() =>
        Enum.GetValues<MaintenanceType>().ToDictionary(type => type, _ => 0);

    private static DemoLine? FindLine(Guid lineId) =>
        Lines.FirstOrDefault(line => line.Id == lineId);

    private static GeneratorTask ToGeneratorTask(DemoLine line, DemoTask task) =>
        new(task.Id, task.Description, task.Type, task.Criticality, task.SystemId,
            ResolveSystemName(line, task.SystemId));

    private static string ResolveSystemName(DemoLine line, Guid systemId) =>
        line.Systems.FirstOrDefault(system => system.Id == systemId)?.Name
        ?? $"System {systemId.ToString()[..8]}";

    private static Task DelayAsync(CancellationToken ct) => Task.Delay(LatencyMs, ct);

    /// <summary>Demo lines shared by both lines; ids are stable so screenshots stay comparable.</summary>
    private static DemoLine CreateAssemblyLine()
    {
        var robot = Id(201);
        var conveyor = Id(202);
        var torque = Id(203);

        return new DemoLine(
            Id(101),
            "Line A - Assembly",
            "Robot assembly and torque fastening",
            [
                new(robot, "Assembly robot", "Six-axis assembly robot", "Operational"),
                new(conveyor, "Conveyor belt", "Main transfer conveyor", "Operational"),
                new(torque, "Torque station", "Fastening and torque verification", "Degraded")
            ],
            [
                new(Id(301), "Inspect robot arm joints", MaintenanceType.Preventive, Criticality.High, robot),
                new(Id(302), "Replace conveyor belt", MaintenanceType.Corrective, Criticality.High, conveyor),
                new(Id(303), "Analyze vibration spectrum", MaintenanceType.Predictive, Criticality.Medium, robot),
                new(Id(304), "Lubricate linear guides", MaintenanceType.Preventive, Criticality.Medium, robot),
                new(Id(305), "Calibrate torque transducer", MaintenanceType.Preventive, Criticality.High, torque),
                new(Id(306), "Repair pneumatic gripper", MaintenanceType.Corrective, Criticality.Medium, torque),
                new(Id(307), "Trend motor current", MaintenanceType.Predictive, Criticality.High, conveyor),
                new(Id(308), "Clean safety sensors", MaintenanceType.Preventive, Criticality.Low, conveyor)
            ]);
    }

    private static DemoLine CreatePackagingLine()
    {
        var labeling = Id(211);
        var boxing = Id(212);
        var palletizer = Id(213);

        return new DemoLine(
            Id(102),
            "Line B - Packaging",
            "Labeling, boxing and palletizing",
            [
                new(labeling, "Labeling machine", "Adhesive label applicator", "Operational"),
                new(boxing, "Boxing machine", "Carton forming and sealing", "Operational"),
                new(palletizer, "Palletizer", "Automatic pallet stacking", "Stopped")
            ],
            [
                new(Id(321), "Clean label applicator", MaintenanceType.Preventive, Criticality.Low, labeling),
                new(Id(322), "Replace suction cups", MaintenanceType.Corrective, Criticality.Medium, boxing),
                new(Id(323), "Inspect palletizer photoeyes", MaintenanceType.Preventive, Criticality.Medium, palletizer),
                new(Id(324), "Analyze servo drive data", MaintenanceType.Predictive, Criticality.High, palletizer),
                new(Id(325), "Adjust box guide rails", MaintenanceType.Corrective, Criticality.Low, boxing),
                new(Id(326), "Lubricate palletizer chain", MaintenanceType.Preventive, Criticality.High, palletizer)
            ]);
    }

    // Builds readable, stable ids for the demo data.
    private static Guid Id(int n) => Guid.Parse($"00000000-0000-0000-0000-{n:D12}");

    /// <summary>Production line used only by the mock.</summary>
    private sealed record DemoLine(
        Guid Id,
        string Name,
        string Process,
        List<EquipmentSystemDto> Systems,
        List<DemoTask> Tasks);

    /// <summary>Task used only by the mock, before its system name is resolved.</summary>
    private sealed record DemoTask(
        Guid Id,
        string Description,
        MaintenanceType Type,
        Criticality Criticality,
        Guid SystemId);
}
