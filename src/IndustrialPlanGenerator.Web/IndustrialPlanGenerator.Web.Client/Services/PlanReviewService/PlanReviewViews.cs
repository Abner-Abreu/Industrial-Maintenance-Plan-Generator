using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.Validations;

namespace IndustrialPlanGenerator.Web.Client.Services.PlanReviewService;

/// <summary>
/// Data returned by the pending-plans query: the plans and the display name
/// of each line.
/// </summary>
/// <param name="Plans">Plans pending review.</param>
/// <param name="LineNames">Line id to display name.</param>
public sealed record PendingPlansView(
    IReadOnlyList<PlanDto> Plans,
    IReadOnlyDictionary<Guid, string> LineNames);

/// <summary>
/// Data returned by the plan-detail query: the dossier and the display names
/// it needs.
/// </summary>
/// <param name="Plan">Dossier of the selected plan.</param>
/// <param name="LineName">Display name of the plan's line.</param>
/// <param name="TechnicianName">Display name of the technician who created the plan.</param>
public sealed record PlanDetailView(
    PlanViewDto Plan,
    string LineName,
    string TechnicianName);

/// <summary>
/// Data returned by the validation-history query: the filtered validations
/// and the display name of each reviewer.
/// </summary>
/// <param name="Validations">Validations matching the active filters.</param>
/// <param name="ReviewerNames">Reviewer id to display name.</param>
public sealed record ValidationHistoryView(
    IReadOnlyList<ValidationDto> Validations,
    IReadOnlyDictionary<Guid, string> ReviewerNames);
