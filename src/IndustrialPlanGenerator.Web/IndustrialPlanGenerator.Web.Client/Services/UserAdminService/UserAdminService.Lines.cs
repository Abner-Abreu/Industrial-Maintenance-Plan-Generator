using System.Net.Http.Json;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Web.Client.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.UserAdminService;

/// <summary>
/// Partial of <see cref="UserAdminService"/> with the production line queries used by the page.
/// </summary>
public sealed partial class UserAdminService
{
    /// <summary>
    /// Retrieves the list of all production lines.
    /// </summary>
    public async Task<ServiceResult<List<LineSummaryDto>>> GetLinesAsync()
    {
        try
        {
            var response = await http.GetAsync("/api/lines");

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<List<LineSummaryDto>>();
                return ServiceResult<List<LineSummaryDto>>.Success(data!);
            }

            return await ApiError.HandleAsync<List<LineSummaryDto>>(response);
        }
        catch (Exception ex)
        {
            return ServiceResult<List<LineSummaryDto>>.Failure($"Network error: {ex.Message}");
        }
    }
}
