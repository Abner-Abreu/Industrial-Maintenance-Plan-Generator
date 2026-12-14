using System.Net.Http.Json;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Users;

namespace IndustrialPlanGenerator.Web.Client.Services.PlanReviewService;

/// <summary>Display-name helpers used by the page service.</summary>
public sealed partial class PlanReviewService
{
    /// <summary>Loads line names. Returns an empty dictionary when the lookup fails.</summary>
    private async Task<IReadOnlyDictionary<Guid, string>> FetchLineNamesAsync()
    {
        try
        {
            var response = await http.GetAsync("/api/lines");
            if (!response.IsSuccessStatusCode)
            {
                return new Dictionary<Guid, string>();
            }

            var data = await response.Content.ReadFromJsonAsync<List<LineSummaryDto>>();
            return (data ?? new List<LineSummaryDto>())
                .ToDictionary(line => line.Id, line => line.Name);
        }
        catch
        {
            // Ignore lookup failures; callers use the shortened id.
            return new Dictionary<Guid, string>();
        }
    }

    /// <summary>Resolves user ids to names. Unresolved ids are omitted.</summary>
    private async Task<IReadOnlyDictionary<Guid, string>> FetchUserNamesAsync(
        IEnumerable<Guid> userIds)
    {
        var names = new Dictionary<Guid, string>();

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
                // Ignore lookup failures for this id.
            }
        }

        return names;
    }

    /// <summary>Returns the line name, or the shortened line id.</summary>
    private static string ResolveLineName(
        Guid lineId, IReadOnlyDictionary<Guid, string> names) =>
        names.TryGetValue(lineId, out var name) && !string.IsNullOrWhiteSpace(name)
            ? name
            : $"Line {lineId.ToString()[..8]}";

    /// <summary>Returns the user name, or the shortened user id.</summary>
    private static string ResolveUserName(
        Guid userId, IReadOnlyDictionary<Guid, string> names) =>
        names.TryGetValue(userId, out var name) && !string.IsNullOrWhiteSpace(name)
            ? name
            : $"User {userId.ToString()[..8]}";
}
