using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Plans;

namespace IndustrialPlanGenerator.Web.Client.Services.LinePlansService.Models;

/// <summary>
/// Data returned by the line-plans query: the line selector options, the selected
/// line and the plans generated for it.
/// </summary>
/// <param name="Lines">Production lines visible to the current user.</param>
/// <param name="SelectedLineId">Selected line; null when there are no visible lines.</param>
/// <param name="Plans">Plans of the selected line in API order.</param>
public sealed record LinePlansView(
    IReadOnlyList<LineSummaryDto> Lines,
    Guid? SelectedLineId,
    IReadOnlyList<PlanListItem> Plans);

/// <summary>Plan summary shown in the list of a production line (RF-11, RF-17).</summary>
/// <param name="Id">Plan ID.</param>
/// <param name="LineId">Line the plan belongs to.</param>
/// <param name="CreatorId">Technician who created the plan.</param>
/// <param name="CreatorName">Display name of the creator, with fallback to the shortened ID.</param>
/// <param name="CreationDate">Creation date.</param>
/// <param name="Status">Validation status of the plan.</param>
/// <param name="AllCriteriaMet">Whether the generation criteria were met.</param>
/// <param name="Parameters">Generation parameters; null when the API does not provide them.</param>
public sealed record PlanListItem(
    Guid Id,
    Guid LineId,
    Guid CreatorId,
    string CreatorName,
    DateOnly CreationDate,
    PlanStatus Status,
    bool AllCriteriaMet,
    PlanParametersDto? Parameters);

/// <summary>
/// Data returned by the plan-detail query: plan header, parameters and ordered tasks.
/// </summary>
/// <param name="PlanId">Plan ID.</param>
/// <param name="LineId">Line the plan belongs to.</param>
/// <param name="LineName">Display name of the line, with fallback to the shortened ID.</param>
/// <param name="CreatorId">Technician who created the plan.</param>
/// <param name="CreatorName">Display name of the creator, with fallback to the shortened ID.</param>
/// <param name="CreationDate">Creation date.</param>
/// <param name="Status">Validation status of the plan.</param>
/// <param name="AllCriteriaMet">Whether the generation criteria were met.</param>
/// <param name="Parameters">Generation parameters; null when the API does not provide them.</param>
/// <param name="Tasks">Tasks of the plan in execution order.</param>
public sealed record PlanDetailView(
    Guid PlanId,
    Guid LineId,
    string LineName,
    Guid CreatorId,
    string CreatorName,
    DateOnly CreationDate,
    PlanStatus Status,
    bool AllCriteriaMet,
    PlanParametersDto? Parameters,
    IReadOnlyList<PlanTaskItem> Tasks);

/// <summary>Task of a plan with its system display name.</summary>
/// <param name="Order">Execution order inside the plan.</param>
/// <param name="TaskId">Task ID.</param>
/// <param name="Description">Task description.</param>
/// <param name="Type">Maintenance type.</param>
/// <param name="Criticality">Task criticality.</param>
/// <param name="SystemId">System the task belongs to.</param>
/// <param name="SystemName">Display name of the system, with fallback to the shortened ID.</param>
public sealed record PlanTaskItem(
    int Order,
    Guid TaskId,
    string Description,
    MaintenanceType Type,
    Criticality Criticality,
    Guid SystemId,
    string SystemName);

/// <summary>
/// Data returned by the traceability query: the plan's line and the flattened
/// traceability rows in the chain order.
/// </summary>
/// <param name="PlanId">Plan ID.</param>
/// <param name="LineId">Line the plan belongs to.</param>
/// <param name="LineName">Display name of the line, with fallback to the shortened ID.</param>
/// <param name="Rows">Traceability rows ordered by task order, assignment, execution and reinspection.</param>
public sealed record PlanTraceabilityView(
    Guid PlanId,
    Guid LineId,
    string LineName,
    IReadOnlyList<PlanTraceabilityRow> Rows);

/// <summary>
/// One traceability row: a task linked to its plan, the assignment that covers it,
/// the recorded execution, the requested reinspection and the plan's latest validation.
/// Stages without a record are null.
/// </summary>
/// <param name="Task">Task of the plan.</param>
/// <param name="Plan">Plan the task belongs to.</param>
/// <param name="Assignment">Assignment of the plan that covers the task; null when the plan has no assignments.</param>
/// <param name="Execution">Execution recorded for the task under the assignment; null when not executed yet.</param>
/// <param name="Reinspection">Reinspection requested for the execution; null when none was requested.</param>
/// <param name="Validation">Latest validation of the plan; null when the plan has not been validated.</param>
public sealed record PlanTraceabilityRow(
    PlanTaskItem Task,
    PlanTraceabilityPlan Plan,
    PlanTraceabilityAssignment? Assignment,
    PlanTraceabilityExecution? Execution,
    PlanTraceabilityReinspection? Reinspection,
    PlanTraceabilityValidation? Validation);

/// <summary>Plan stage of a traceability row.</summary>
/// <param name="Id">Plan ID.</param>
/// <param name="CreationDate">Creation date.</param>
/// <param name="CreatorName">Display name of the creator.</param>
/// <param name="Status">Validation status of the plan.</param>
public sealed record PlanTraceabilityPlan(
    Guid Id,
    DateOnly CreationDate,
    string CreatorName,
    PlanStatus Status);

/// <summary>Assignment stage of a traceability row (ASG-3).</summary>
/// <param name="Id">Assignment ID.</param>
/// <param name="OperatorId">Assigned operator.</param>
/// <param name="OperatorName">Display name of the operator, with fallback to the shortened ID.</param>
/// <param name="Date">Assignment date.</param>
public sealed record PlanTraceabilityAssignment(
    Guid Id,
    Guid OperatorId,
    string OperatorName,
    DateOnly Date);

/// <summary>Execution stage of a traceability row (EJE-2).</summary>
/// <param name="Id">Execution ID.</param>
/// <param name="Date">Execution date.</param>
/// <param name="Compliance">Whether the execution complied with the task.</param>
/// <param name="Comments">Observations recorded in the execution.</param>
public sealed record PlanTraceabilityExecution(
    Guid Id,
    DateOnly Date,
    bool Compliance,
    string? Comments);

/// <summary>Reinspection stage of a traceability row (REI-2).</summary>
/// <param name="Id">Reinspection ID.</param>
/// <param name="Date">Request date.</param>
/// <param name="Status">Reinspection status.</param>
/// <param name="SupportTechnicianId">Support technician; null when none was requested.</param>
/// <param name="SupportTechnicianName">Display name of the support technician; null when none was requested.</param>
/// <param name="ManualResult">Manual result; null while not recorded.</param>
/// <param name="ResultDate">Date the manual result was recorded; null while not recorded.</param>
public sealed record PlanTraceabilityReinspection(
    Guid Id,
    DateOnly Date,
    ReinspectionStatus Status,
    Guid? SupportTechnicianId,
    string? SupportTechnicianName,
    string? ManualResult,
    DateOnly? ResultDate);

/// <summary>Validation stage of a traceability row (VAL-2).</summary>
/// <param name="Id">Validation ID.</param>
/// <param name="ValidationDate">Validation date.</param>
/// <param name="Result">Validation result.</param>
/// <param name="ReviewerId">Plant manager or technician who validated the plan.</param>
/// <param name="ReviewerName">Display name of the reviewer, with fallback to the shortened ID.</param>
/// <param name="Comments">Observations recorded with the validation.</param>
public sealed record PlanTraceabilityValidation(
    Guid Id,
    DateOnly ValidationDate,
    ValidationResult Result,
    Guid ReviewerId,
    string ReviewerName,
    string Comments);
