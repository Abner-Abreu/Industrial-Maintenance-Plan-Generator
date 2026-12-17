// using IndustrialPlanGenerator.Web.Client.Pages;
using IndustrialPlanGenerator.Web.Server.Components;
using IndustrialPlanGenerator.Web.Server.Seeding;
using IndustrialPlanGenerator.Services;
using IndustrialPlanGenerator.Data.Postgres;
using IndustrialPlanGenerator.Data.Mongo;
using IndustrialPlanGenerator.Web.Client.Components.Table;
using IndustrialPlanGenerator.Web.Client.Pages.ReportsPage.Components;
using IndustrialPlanGenerator.Web.Server.Errors;
using IndustrialPlanGenerator.Web.Server.Auth;
using IndustrialPlanGenerator.Web.Server.Endpoints;
using IndustrialPlanGenerator.Web.Server.Configuration;

// Loads the optional .env file into environment variables before the configuration is
// built, so its values override appsettings.*.json (the real environment always wins).
DotEnv.Load();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();

// Register Data Layers
builder.Services.AddPostgresData(builder.Configuration);
builder.Services.AddMongoData(builder.Configuration);

builder.Services.AddApplicationServices();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Register seeder
builder.Services.AddScoped<IDatabaseSeeder, DatabaseSeeder>();

var app = builder.Build();


// Para /api responde GlobalExceptionHandler; para las páginas Blazor, /Error.
app.UseExceptionHandler("/Error", createScopeForErrors: true);


// Seed database in development
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<IDatabaseSeeder>();
    await seeder.SeedAsync();
    
    app.UseWebAssemblyDebugging();
}
else
{
    
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapAuthEndpoints();
app.MapUserEndpoints();
app.MapLineEndpoints();
app.MapSystemEndpoints();
app.MapSensorEndpoints();
app.MapCatalogEndpoints();
app.MapEquipmentStatusEndpoints();
app.MapPlansEndpoints();
app.MapPlanAssigEndpoints();
app.MapPlanExecEndpoints();
app.MapPlanValidationEndpoints();
app.MapReinspectionEndpoints();
app.MapReportEndpoints();
app.MapTaskBankEndpoints();
app.MapTelemetryEndpoints();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(IndustrialPlanGenerator.Web.Client._Imports).Assembly);

// special endpoint used for exporting PDF files
app.MapPost("/api/table/pdf", (TableSnapshot snapshot, string? title) =>
{
    var pdf = TablePdfExporter.Export(snapshot, title);
    return Results.File(pdf, "application/pdf", "table.pdf");
});

app.MapPost("/api/reports/comparison/pdf", (ComparisonReport report, string? title) =>
        Results.File(ComparisonPdfExporter.Export(report, title), "application/pdf", "comparison.pdf"))
    .RequireAuthorization();

app.Run();
