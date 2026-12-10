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
/// <see cref="ApiError.HandleAsync{T}"/> (composition, no inheritance).
/// </para>
/// </summary>
public sealed partial class PlanReviewService(HttpClient http) : IPlanReviewService
{
    /// <inheritdoc />
    public async Task<ServiceResult<List<PlanDto>>> GetPendingPlansAsync()
    {
        try
        {
            // Plans pending review are the ones still in the Generated state.
            var response = await http.GetAsync("/api/planes?status=Generated");

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<List<PlanDto>>();
                return ServiceResult<List<PlanDto>>.Success(data!);
            }

            return await ApiError.HandleAsync<List<PlanDto>>(response);
        }
        catch (Exception ex)
        {
            return ServiceResult<List<PlanDto>>.Failure(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PlanViewDto>> GetPlanByIdAsync(Guid id)
    {
        try
        {
            var response = await http.GetAsync($"/api/planes/{id}");

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<PlanViewDto>();
                return ServiceResult<PlanViewDto>.Success(data!);
            }

            return await ApiError.HandleAsync<PlanViewDto>(response);
        }
        catch (Exception ex)
        {
            return ServiceResult<PlanViewDto>.Failure(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ValidationDto>> ValidatePlanAsync(Guid planId, ValidCreateDto request)
    {
        try
        {
            // On success the API answers 201 Created with the stored validation.
            // A 422 means a business rule was violated (e.g. RI-32: plan without
            // criteria met cannot be approved, or rejection without observations);
            // the current endpoint answers it without a body, so ApiError falls
            // back to a generic message — improvement pending on the backend.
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
    public async Task<ServiceResult<List<ValidationDto>>> GetValidationsAsync(Guid? reviewerId, ValidationResult? result, DateOnly? date)
    {
        try
        {
            // Optional filters are appended only when provided; enums travel as
            // their name ("Approved"/"Rejected") and dates as ISO (yyyy-MM-dd),
            // which is what the [AsParameters] binding on the server expects.
            var query = new List<string>();
            if (reviewerId.HasValue) query.Add($"reviewerId={reviewerId}");
            if (result.HasValue) query.Add($"result={result?.ToString()}");
            if (date.HasValue) query.Add($"date={date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");

            var requestUrl = query.Count > 0
                ? $"/api/validaciones?{string.Join("&", query)}"
                : "/api/validaciones";

            var response = await http.GetAsync(requestUrl);

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<List<ValidationDto>>();
                return ServiceResult<List<ValidationDto>>.Success(data!);
            }

            return await ApiError.HandleAsync<List<ValidationDto>>(response);
        }
        catch (Exception ex)
        {
            return ServiceResult<List<ValidationDto>>.Failure(ex.Message);
        }
    }
}
