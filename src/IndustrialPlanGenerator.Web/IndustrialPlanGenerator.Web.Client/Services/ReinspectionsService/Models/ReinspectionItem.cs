using IndustrialPlanGenerator.Domain.Enums;

namespace IndustrialPlanGenerator.Web.Client.Services.ReInspectionsService.Models;

/// <summary>Reinspection as shown in the list and in the detail.</summary>
/// <param name="Id">Reinspection ID.</param>
/// <param name="ExecutionId">Reinspected execution.</param>
/// <param name="TaskId">Reinspected task.</param>
/// <param name="TaskDescription">Task description; null when it cannot be resolved.</param>
/// <param name="LineId">Line; null when it cannot be resolved (only resolved for operators).</param>
/// <param name="LineName">Line name; null when <paramref name="LineId"/> is null.</param>
/// <param name="Comments">Comments of the request.</param>
/// <param name="SupportTechnicianId">Support technician; null when none was requested.</param>
/// <param name="SupportTechnicianName">Support technician name; null when there is none.</param>
/// <param name="Date">Creation date.</param>
/// <param name="Status">Reinspection status.</param>
/// <param name="ManualResult">Manual result; null while not recorded.</param>
public sealed record ReinspectionItem(
    Guid Id,
    Guid ExecutionId,
    Guid TaskId,
    string? TaskDescription,
    Guid? LineId,
    string? LineName,
    string Comments,
    Guid? SupportTechnicianId,
    string? SupportTechnicianName,
    DateOnly Date,
    ReinspectionStatus Status,
    string? ManualResult);