using System.Text.Json;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Users;

namespace IndustrialPlanGenerator.Web.Client.Services.LinePlansService;

/// <summary>Display-name lookups used by the page service.</summary>
public sealed partial class LinePlansService
{
    /// <summary>
    /// Loads the line detail (LIN-2) used to resolve the line and system names.
    /// Returns null when the lookup fails; callers fall back to the shortened ids.
    /// </summary>
    private async Task<LineDetailDto?> FetchLineDetailAsync(Guid lineId, CancellationToken ct) =>
        await TryGetAsync<LineDetailDto>($"/api/lines/{lineId}", ct);

    /// <summary>Returns the line name, or the shortened line id.</summary>
    private static string ResolveLineName(Guid lineId, LineDetailDto? line) =>
        !string.IsNullOrWhiteSpace(line?.Name)
            ? line.Name
            : $"Line {lineId.ToString()[..8]}";

    /// <summary>Builds the system id to name map from the line detail.</summary>
    private static IReadOnlyDictionary<Guid, string> GetSystemNames(LineDetailDto? line)
    {
        var names = new Dictionary<Guid, string>();
        if (line is null)
        {
            return names;
        }

        foreach (var system in line.Systems)
        {
            if (!string.IsNullOrWhiteSpace(system.Name))
            {
                names[system.Id] = system.Name;
            }
        }

        return names;
    }

    /// <summary>Returns the system name, or the shortened system id.</summary>
    private static string ResolveSystemName(Guid systemId, IReadOnlyDictionary<Guid, string> names) =>
        names.TryGetValue(systemId, out var name) && !string.IsNullOrWhiteSpace(name)
            ? name
            : $"System {systemId.ToString()[..8]}";

    /// <summary>
    /// Resolves user ids to names through USR-2. Unresolved ids are omitted so
    /// callers can use the shortened id without breaking.
    /// </summary>
    private async Task<IReadOnlyDictionary<Guid, string>> FetchUserNamesAsync(
        IEnumerable<Guid> userIds, CancellationToken ct)
    {
        var names = new Dictionary<Guid, string>();

        foreach (var userId in userIds.Distinct())
        {
            var user = await TryGetAsync<UserDetailDto>($"/api/users/{userId}", ct);
            if (user is not null && !string.IsNullOrWhiteSpace(user.Name))
            {
                names[userId] = user.Name;
            }
        }

        return names;
    }

    /// <summary>Returns the user name, or the shortened user id.</summary>
    private static string ResolveUserName(Guid userId, IReadOnlyDictionary<Guid, string> names) =>
        names.TryGetValue(userId, out var name) && !string.IsNullOrWhiteSpace(name)
            ? name
            : $"User {userId.ToString()[..8]}";

    /// <summary>
    /// Returns the creator name provided by the API when present, otherwise the
    /// resolved user name or the shortened user id.
    /// </summary>
    private static string ResolveCreatorName(
        Guid creatorId, string? providedName, IReadOnlyDictionary<Guid, string> names) =>
        !string.IsNullOrWhiteSpace(providedName)
            ? providedName
            : ResolveUserName(creatorId, names);

    /// <summary>
    /// Sends a lookup GET request and returns null on any failure. Cancellation
    /// is propagated; every other failure only degrades the display text.
    /// </summary>
    private async Task<T?> TryGetAsync<T>(string url, CancellationToken ct) where T : class
    {
        try
        {
            using var response = await http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(ct);
            return string.IsNullOrWhiteSpace(json)
                ? null
                : JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
