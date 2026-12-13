using System.Globalization;
using System.Net.Http.Json;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.Validations;
using IndustrialPlanGenerator.Web.Client.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.PlanReviewService;

/// <summary>
/// Client service for the Plan Review &amp; Validation page (issue #45).
/// Single entry point for the Plant Manager to interact with the plan review API:
/// lists plans pending review, inspects plan details, validates plans (RF-12) and
/// queries past validations (RF-19).
/// <para>
/// Every method returns a <see cref="ServiceResult{T}"/> so the UI always receives
/// either data or a user-friendly error message. HTTP failures are translated by
/// <see cref="ApiError.HandleAsync{T}"/>.
/// </para>
/// </summary>
public sealed partial class PlanReviewService(HttpClient http) : IPlanReviewService
{
    /// <inheritdoc />
    public async Task<ServiceResult<PendingPlansView>> GetPendingPlansAsync()
    {
        try
        {
            // Plans pending review are the ones still in the Generated state.
            var plansResponse = await http.GetAsync("/api/planes?status=Generated");

            if (!plansResponse.IsSuccessStatusCode)
            {
                return await ApiError.HandleAsync<PendingPlansView>(plansResponse);
            }

            var plans = await plansResponse.Content.ReadFromJsonAsync<List<PlanDto>>()
                ?? new List<PlanDto>();

            // Resolve line names; missing ids use the shortened id.
            var lineNames = await FetchLineNamesAsync();
            var resolvedNames = plans
                .Select(plan => plan.lineId)
                .Distinct()
                .ToDictionary(lineId => lineId, lineId => ResolveLineName(lineId, lineNames));

            return ServiceResult<PendingPlansView>.Success(
                new PendingPlansView(plans, resolvedNames));
        }
        catch (Exception ex)
        {
            return ServiceResult<PendingPlansView>.Failure(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PlanDetailView>> GetPlanDetailAsync(Guid id)
    {
        try
        {
            var response = await http.GetAsync($"/api/planes/{id}");

            if (!response.IsSuccessStatusCode)
            {
                return await ApiError.HandleAsync<PlanDetailView>(response);
            }

            var plan = await response.Content.ReadFromJsonAsync<PlanViewDto>();
            if (plan is null)
            {
                return ServiceResult<PlanDetailView>.Failure("The plan could not be read.");
            }

            // Resolve both display names concurrently.
            var lineNamesTask = FetchLineNamesAsync();
            var userNamesTask = FetchUserNamesAsync([plan.Plan.techId]);
            await Task.WhenAll(lineNamesTask, userNamesTask);

            var lineNames = await lineNamesTask;
            var userNames = await userNamesTask;

            return ServiceResult<PlanDetailView>.Success(new PlanDetailView(
                plan,
                ResolveLineName(plan.Plan.lineId, lineNames),
                ResolveUserName(plan.Plan.techId, userNames)));
        }
        catch (Exception ex)
        {
            return ServiceResult<PlanDetailView>.Failure(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ValidationDto>> ValidatePlanAsync(Guid planId, ValidCreateDto request)
    {
        try
        {
            // The API answers 201 Created with the stored validation. A 422 means
            // a business rule was violated (e.g. RI-32: plan without criteria met
            // cannot be approved, or rejection without observations).
            var response = await http.PostAsJsonAsync($"/api/planes/{planId}/validaciones", request);

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<ValidationDto>();
                return ServiceResult<ValidationDto>.Success(data!);
            }

            return await ApiError.HandleAsync<ValidationDto>(response);
        }
        catch (Exception ex)
        {
            return ServiceResult<ValidationDto>.Failure(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ValidationHistoryView>> GetValidationsAsync(
        Guid? reviewerId, ValidationResult? result, DateOnly? date)
    {
        try
        {
            // Optional filters are appended only when provided. Enums use their
            // name and dates use ISO format (yyyy-MM-dd).
            var query = new List<string>();
            if (reviewerId.HasValue) query.Add($"reviewerId={reviewerId}");
            if (result.HasValue) query.Add($"result={result?.ToString()}");
            if (date.HasValue) query.Add($"date={date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");

            var requestUrl = query.Count > 0
                ? $"/api/validaciones?{string.Join("&", query)}"
                : "/api/validaciones";

            var response = await http.GetAsync(requestUrl);

            if (!response.IsSuccessStatusCode)
            {
                return await ApiError.HandleAsync<ValidationHistoryView>(response);
            }

            var validations = await response.Content.ReadFromJsonAsync<List<ValidationDto>>()
                ?? new List<ValidationDto>();

            var userNames = await FetchUserNamesAsync(
                validations.Select(validation => validation.planManagerId));
            var reviewerNames = validations
                .Select(validation => validation.planManagerId)
                .Distinct()
                .ToDictionary(
                    reviewerId => reviewerId,
                    reviewerId => ResolveUserName(reviewerId, userNames));

            return ServiceResult<ValidationHistoryView>.Success(
                new ValidationHistoryView(validations, reviewerNames));
        }
        catch (Exception ex)
        {
            return ServiceResult<ValidationHistoryView>.Failure(ex.Message);
        }
    }
}
