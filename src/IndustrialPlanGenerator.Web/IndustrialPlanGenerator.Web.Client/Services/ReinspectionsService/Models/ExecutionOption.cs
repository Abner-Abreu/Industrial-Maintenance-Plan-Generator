using IndustrialPlanGenerator.Domain.Enums;

namespace IndustrialPlanGenerator.Web.Client.Services.ReInspectionsService.Models;

/// <summary>
/// Execution that the operator can choose to request a reinspection.
/// Only executions with <c>compliance == false</c> are offered.
/// </summary>
/// <param name="ExecutionId">Execution ID.</param>
/// <param name="TaskId">ID of the executed task.</param>
/// <param name="TaskDescription">Description of the executed task.</param>
/// <param name="Criticality">Criticality of the task.</param>
/// <param name="PlanId">Plan the task belongs to.</param>
/// <param name="AssignationDate">Date of the assignation (executions have no date of their own).</param>
/// <param name="ExecutionComments">Observations recorded in the execution.</param>
public sealed record ExecutionOption(
    Guid ExecutionId,
    Guid TaskId,
    string TaskDescription,
    Criticality Criticality,
    Guid PlanId,
    DateOnly AssignationDate,
    string? ExecutionComments);