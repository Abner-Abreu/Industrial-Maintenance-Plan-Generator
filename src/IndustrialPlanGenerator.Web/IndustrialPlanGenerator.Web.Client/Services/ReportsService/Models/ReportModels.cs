using IndustrialPlanGenerator.Domain.Enums;

namespace IndustrialPlanGenerator.Web.Client.Services.ReportsService.Models;

/// <summary>Compliance counters over task executions.</summary>
/// <param name="Executions">Total executions.</param>
/// <param name="Fulfilled">Executions marked as completed.</param>
public sealed record ComplianceModel(int Executions, int Fulfilled)
{
    /// <summary>Value between 0 and 1; null when there are no executions.</summary>
    public double? Rate => Executions == 0 ? null : (double)Fulfilled / Executions;
}

/// <summary>Plan of a line with its parameters (REP-1).</summary>
public sealed record PlanReportModel(
    Guid PlanId, DateOnly CreationDate, string CreatorName,
    double Preventive, double Corrective, double Predictive);

/// <summary>Task with its number of executions (REP-2).</summary>
public sealed record ExecutedTaskModel(
    Guid TaskId, string Description, Criticality Criticality, string SystemName, int Executions);

/// <summary>Compliance for one criticality level.</summary>
public sealed record CriticalityComplianceModel(Criticality Criticality, ComplianceModel Compliance);

/// <summary>Performance of an operator in a plan (REP-4).</summary>
public sealed record OperatorPerformanceModel(
    Guid OperatorId, string OperatorName, ComplianceModel Total,
    IReadOnlyList<CriticalityComplianceModel> ByCriticality);

/// <summary>Number of tasks of a plan for a system and criticality.</summary>
public sealed record DistributionModel(string SystemName, Criticality Criticality, int TaskCount);

/// <summary>One plan inside the comparison (REP-5).</summary>
/// <param name="Label">
/// Built from the plan's systems: the two with the most tasks plus "+N" for the rest,
/// with a "#2", "#3" suffix when two plans of a line get the same text.
/// </param>
/// <param name="PlanId">
/// Matched by position with REP-1, only when both return the same number of plans for the line;
/// otherwise null, like the date and the creator.
/// </param>
/// <param name="CreationDate">From REP-1.</param>
/// <param name="CreatorName">From REP-1.</param>
/// <param name="CriteriaMet">Whether the plan met all the balance criteria.</param>
/// <param name="Distribution">Tasks by system and criticality.</param>
public sealed record PlanComparisonModel(
    string Label, Guid? PlanId, DateOnly? CreationDate, string? CreatorName, bool CriteriaMet,
    IReadOnlyList<DistributionModel> Distribution);

/// <summary>Plans of one line inside the comparison.</summary>
public sealed record LinePlanComparisonModel(
    Guid LineId, string LineName, IReadOnlyList<PlanComparisonModel> Plans);

/// <summary>Compliance by criticality level in a line (REP-6).</summary>
public sealed record LineCorrelationModel(
    Guid LineId, string LineName, IReadOnlyList<CriticalityComplianceModel> Levels);

/// <summary>Task of the non-compliance ranking.</summary>
/// <param name="TaskId">Task ID.</param>
/// <param name="Description">Task description.</param>
/// <param name="LineName">Line the task belongs to.</param>
/// <param name="TechnicianName">Creator; null when REP-7 does not return the task.</param>
/// <param name="Compliance">Calculated from REP-6.</param>
public sealed record NonComplianceTaskModel(
    Guid TaskId, string Description, string LineName, string? TechnicianName,
    ComplianceModel Compliance);

/// <summary>Compliance of one operator.</summary>
public sealed record OperatorComplianceModel(
    Guid OperatorId, string OperatorName, ComplianceModel Compliance);

/// <summary>Reinspection comparison for one shift.</summary>
/// <param name="ShiftId">Shift ID.</param>
/// <param name="ShiftName">Shift name.</param>
/// <param name="RequestersPercentage">
/// As sent by REP-8 (0 to 100): share of the shift's operators who requested a reinspection.
/// </param>
/// <param name="ShiftAverage">Compliance of all the shift's operators in the line.</param>
/// <param name="Requesters">Compliance of each operator who requested a reinspection.</param>
public sealed record ShiftReinspectionModel(
    Guid ShiftId, string ShiftName, double RequestersPercentage, ComplianceModel ShiftAverage,
    IReadOnlyList<OperatorComplianceModel> Requesters);