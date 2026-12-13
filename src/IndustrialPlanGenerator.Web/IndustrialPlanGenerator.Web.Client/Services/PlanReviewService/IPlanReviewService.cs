using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.Validations;
using IndustrialPlanGenerator.Web.Client.Components.Table;
using IndustrialPlanGenerator.Web.Client.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.PlanReviewService;

/// <summary>
/// Contract for the Plan Review &amp; Validation page (issue #45).
/// Lets the Plant Manager list plans pending review, inspect a plan,
/// validate it (approve/reject with observations) and query past validations.
/// </summary>
public interface IPlanReviewService
{
    /// <summary>
    /// Lists the maintenance plans pending review (status = Generated).
    /// </summary>
    Task<ServiceResult<List<PlanDto>>> GetPendingPlansAsync();

    /// <summary>
    /// Gets the full detail of a maintenance plan (tasks and parameters included).
    /// </summary>
    Task<ServiceResult<PlanViewDto>> GetPlanByIdAsync(Guid id);

    /// <summary>
    /// Validates a plan: approves or rejects it with observations, optionally
    /// requesting the generation of a new plan (RF-12).
    /// </summary>
    Task<ServiceResult<ValidationDto>> ValidatePlanAsync(Guid planId, ValidCreateDto request);

    /// <summary>
    /// Lists validations filtered by reviewer, result and/or date (RF-19).
    /// </summary>
    Task<ServiceResult<List<ValidationDto>>> GetValidationsAsync(Guid? reviewerId, ValidationResult? result, DateOnly? date);

    /// <summary>
    /// Resolves production line ids to their display names. Display-only
    /// lookups go through this page service so the page does not depend on
    /// the lines management service.
    /// </summary>
    Task<ServiceResult<IReadOnlyDictionary<Guid, string>>> GetLineNamesAsync();

    /// <summary>
    /// Resolves user ids to their display names. The lookup is best-effort:
    /// ids that cannot be resolved are omitted so the page can fall back to a
    /// shortened id without breaking.
    /// </summary>
    Task<ServiceResult<IReadOnlyDictionary<Guid, string>>> GetUserNamesAsync(IReadOnlyCollection<Guid> userIds);

    /// <summary>
    /// Exports the visible table snapshot to PDF. The real implementation
    /// calls the server-side exporter; the mock returns a demo PDF.
    /// </summary>
    Task<ServiceResult<byte[]>> ExportTablePdfAsync(TableSnapshot snapshot, string title);
}
