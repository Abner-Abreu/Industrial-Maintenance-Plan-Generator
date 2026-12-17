using Blazored.LocalStorage;
using IndustrialPlanGenerator.Web.Client.Services;
using IndustrialPlanGenerator.Web.Client.Services.CatalogsService;
using IndustrialPlanGenerator.Web.Client.Services.EquipmentMonitoringService;
using IndustrialPlanGenerator.Web.Client.Services.LinePlansService;
using IndustrialPlanGenerator.Web.Client.Services.LinesManagementService;
using IndustrialPlanGenerator.Web.Client.Services.MyPlansService;
using IndustrialPlanGenerator.Web.Client.Services.PlanReviewService;
using IndustrialPlanGenerator.Web.Client.Services.PlanGeneratorService;
using IndustrialPlanGenerator.Web.Client.Services.PlanAssignationsService;
using IndustrialPlanGenerator.Web.Client.Services.ReInspectionsService;
using IndustrialPlanGenerator.Web.Client.Services.ReportsService;
using IndustrialPlanGenerator.Web.Client.Services.TaskBankService;
using IndustrialPlanGenerator.Web.Client.Services.UserAdminService;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddScoped<AuthMessageHandler>();

builder.Services.AddScoped(sp =>
{
    var handler = sp.GetRequiredService<AuthMessageHandler>();
    handler.InnerHandler = new HttpClientHandler();
    return new HttpClient(handler) { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) };
});

builder.Services.AddBlazoredLocalStorage();
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddScoped<JwtAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp =>
    sp.GetRequiredService<JwtAuthStateProvider>());

builder.Services.AddScoped<ILinesManagementService, LinesManagementService>();
// Fake lines management service, works for testing, uncomment the line below and comment the one above
// builder.Services.AddScoped<ILinesManagementService, FakeLinesManagementService>();

builder.Services.AddScoped<ICatalogsService, CatalogsService>();
// builder.Services.AddScoped<ICatalogsService, MockCatalogsService>();

builder.Services.AddScoped<ITaskBankService, TaskBankService>();
// builder.Services.AddScoped<ITaskBankService, FakeTaskBankService>();

builder.Services.AddScoped<IEquipmentMonitoringService, EquipmentMonitoringService>();
// builder.Services.AddScoped<IEquipmentMonitoringService, FakeEquipmentMonitoringService>();

builder.Services.AddScoped<IAssignationsService, AssignationsService>();
// builder.Services.AddScoped<IAssignationsService, FakeAssignationsService>();

builder.Services.AddScoped<IMyPlansService, MyPlansService>();
//builder.Services.AddScoped<IMyPlansService, MockMyPlansService>();

builder.Services.AddScoped<AuthService>();

builder.Services.AddScoped<IUserAdminService, UserAdminService>();

builder.Services.AddScoped<IPlanReviewService, PlanReviewService>();
//builder.Services.AddScoped<IPlanReviewService, MockPlanReviewService>();

builder.Services.AddScoped<IPlanGeneratorService, PlanGeneratorService>();
//builder.Services.AddScoped<IPlanGeneratorService, MockPlanGeneratorService>();

builder.Services.AddScoped<IReInspectionsService, ReInspectionsService>();
// builder.Services.AddScoped<IReInspectionsService, MockReInspectionsService>();

builder.Services.AddScoped<ILinePlansService, LinePlansService>();
// builder.Services.AddScoped<ILinePlansService, MockLinePlansService>();

builder.Services.AddScoped<IReportsService, ReportsService>();
// builder.Services.AddScoped<IReportsService, MockReportsService>();

await builder.Build().RunAsync();