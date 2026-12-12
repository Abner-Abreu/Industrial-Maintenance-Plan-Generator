namespace IndustrialPlanGenerator.Web.Client.Services.PlanAssignationsService.Models;

/// <summary>
/// Short description of a plan, enough to identify it in lists and selectors.
/// </summary>
/// <param name="Id">Plan's Id.</param>
/// <param name="LineId">Line the plan belongs to.</param>
/// <param name="CreatorId">Id of the technician who created the plan.</param>
/// <param name="CreatorName">Name of the technician who created the plan.</param>
/// <param name="CreationDate">Date the plan was created.</param>
public sealed record PlanSummary(Guid Id, Guid LineId, Guid CreatorId, string CreatorName, DateOnly CreationDate);

/// <summary>
/// Assignation ready to be shown: ids already resolved to names.
/// </summary>
/// <param name="Id">Assignation's Id.</param>
/// <param name="Date">Date of the assignation.</param>
/// <param name="OperatorId">Operator's Id.</param>
/// <param name="OperatorName">Operator's name.</param>
/// <param name="Plan">Plan the operator is assigned to.</param>
public sealed record AssignationItem(Guid Id, DateOnly Date, Guid OperatorId, string OperatorName, PlanSummary Plan);