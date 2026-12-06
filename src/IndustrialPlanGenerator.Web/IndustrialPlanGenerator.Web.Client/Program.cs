using Blazored.LocalStorage;
using IndustrialPlanGenerator.Web.Client.Services;
using IndustrialPlanGenerator.Web.Client.Services.CatalogsService;
using IndustrialPlanGenerator.Web.Client.Services.EquipmentMonitoringService;
using IndustrialPlanGenerator.Web.Client.Services.LinesManagementService;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddScoped(sp =>
    new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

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

// builder.Services.AddScoped<IEquipmentMonitoringService, EquipmentMonitoringService>();
builder.Services.AddScoped<IEquipmentMonitoringService, FakeEquipmentMonitoringService>();

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

builder.Services.AddScoped<AuthService>();

await builder.Build().RunAsync();