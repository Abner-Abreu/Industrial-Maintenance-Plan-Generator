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
    /// Lists the maintenance plans pending review (status = Generated) together
    /// with the display name of their lines.
    /// </summary>
    Task<ServiceResult<PendingPlansView>> GetPendingPlansAsync();

    /// <summary>
    /// Gets the full detail of a maintenance plan (tasks and parameters included)
    /// together with the display names of its line and creator.
    /// </summary>
    Task<ServiceResult<PlanDetailView>> GetPlanDetailAsync(Guid id);

    /// <summary>
    /// Validates a plan: approves or rejects it with observations, optionally
    /// requesting the generation of a new plan (RF-12).
    /// </summary>
    Task<ServiceResult<ValidationDto>> ValidatePlanAsync(Guid planId, ValidCreateDto request);

    /// <summary>
    /// Lists validations filtered by reviewer, result and/or date (RF-19),
    /// together with the display name of every reviewer in the result.
    /// </summary>
    Task<ServiceResult<ValidationHistoryView>> GetValidationsAsync(
        Guid? reviewerId, ValidationResult? result, DateOnly? date);

    /// <summary>
    /// Exports the visible table snapshot to PDF.
    /// </summary>
    Task<ServiceResult<byte[]>> ExportTablePdfAsync(TableSnapshot snapshot, string title);
}
