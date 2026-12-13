using System.Net.Http.Json;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.PlanReviewService;

/// <summary>
/// Display-name lookups used by the Plan Review page. They live in this page
/// service so its components do not depend on other pages' services.
/// </summary>
public sealed partial class PlanReviewService
{
    /// <inheritdoc />
    public async Task<ServiceResult<IReadOnlyDictionary<Guid, string>>> GetLineNamesAsync()
    {
        try
        {
            var response = await http.GetAsync("/api/lines");

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<List<LineSummaryDto>>();
                IReadOnlyDictionary<Guid, string> names = (data ?? new List<LineSummaryDto>())
                    .ToDictionary(line => line.Id, line => line.Name);

                return ServiceResult<IReadOnlyDictionary<Guid, string>>.Success(names);
            }

            return await ApiError.HandleAsync<IReadOnlyDictionary<Guid, string>>(response);
        }
        catch (Exception ex)
        {
            return ServiceResult<IReadOnlyDictionary<Guid, string>>.Failure(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<IReadOnlyDictionary<Guid, string>>> GetUserNamesAsync(
        IReadOnlyCollection<Guid> userIds)
    {
        ArgumentNullException.ThrowIfNull(userIds);

        var names = new Dictionary<Guid, string>();

        // Display-only lookup: keep the names that resolve and let the page
        // fall back to the shortened id for the rest.
        foreach (var userId in userIds.Distinct())
        {
            try
            {
                var response = await http.GetAsync($"/api/users/{userId}");
                if (!response.IsSuccessStatusCode)
                {
                    continue;
                }

                var user = await response.Content.ReadFromJsonAsync<UserDetailDto>();
                if (user is not null && !string.IsNullOrWhiteSpace(user.Name))
                {
                    names[userId] = user.Name;
                }
            }
            catch
            {
                // A failed lookup must not break the page.
            }
        }

        return ServiceResult<IReadOnlyDictionary<Guid, string>>.Success(names);
    }
}
