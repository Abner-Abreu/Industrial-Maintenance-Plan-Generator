using System.Net.Http.Json;
using IndustrialPlanGenerator.Services.Contracts.Catalogs;
using IndustrialPlanGenerator.Web.Client.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.UserAdminService;

/// <summary>
/// Partial of <see cref="UserAdminService"/> with the catalog queries used by the page (work shifts).
/// </summary>
public sealed partial class UserAdminService
{
    /// <summary>
    /// Retrieves the list of available work shifts.
    /// </summary>
    public async Task<ServiceResult<List<ShiftDto>>> GetShiftsAsync()
    {
        try
        {
            var response = await http.GetAsync("/api/catalogs/shifts");

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<List<ShiftDto>>();
                return ServiceResult<List<ShiftDto>>.Success(data!);
            }

            return await ApiError.HandleAsync<List<ShiftDto>>(response);
        }
        catch (Exception ex)
        {
            return ServiceResult<List<ShiftDto>>.Failure($"Network error: {ex.Message}");
        }
    }
}
