namespace IndustrialPlanGenerator.Web.Client.Services.UserAdminService;

/// <summary>
/// Single data-access service for the user administration page (Administrator role),
/// communicating with the backend API. Implemented as partial classes by responsibility:
/// users (UserAdminService.Users.cs), lines (UserAdminService.Lines.cs) and
/// catalogs (UserAdminService.Catalogs.cs).
/// </summary>
public sealed partial class UserAdminService(HttpClient http) : ApiServiceBase, IUserAdminService
{
}
