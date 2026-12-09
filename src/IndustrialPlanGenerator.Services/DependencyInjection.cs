using Microsoft.Extensions.DependencyInjection;
using IndustrialPlanGenerator.Services.Contracts.Auth;
using IndustrialPlanGenerator.Services.Access;
using IndustrialPlanGenerator.Services.Auth;
using IndustrialPlanGenerator.Services.Catalogs;
using IndustrialPlanGenerator.Services.EquipmentStatus;
using IndustrialPlanGenerator.Services.Lines;
using IndustrialPlanGenerator.Services.Sensors;
using IndustrialPlanGenerator.Services.Systems;
using IndustrialPlanGenerator.Services.Users;
using IndustrialPlanGenerator.Services.AssigPlansService;
using IndustrialPlanGenerator.Services.PlanExecService;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.Reports;
using IndustrialPlanGenerator.Services.Contracts.TaskBank;
using IndustrialPlanGenerator.Services.Contracts.Telemetry;
using IndustrialPlanGenerator.Services.Plans;
using IndustrialPlanGenerator.Services.PlanValidations;
using IndustrialPlanGenerator.Services.Reinspection;
using IndustrialPlanGenerator.Services.Report;
using IndustrialPlanGenerator.Services.TaskBank;
using IndustrialPlanGenerator.Services.Telemetry;

namespace IndustrialPlanGenerator.Services;

/// <summary>Registration of the Application layer services in the dependency injection container.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the Application layer services. Each team member adds their services here,
    /// for example: <c>services.AddScoped&lt;IAuthService, AuthService&gt;();</c>
    /// </summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ILineAccessPolicy, LineAccessPolicy>();
        services.AddScoped<ILineService, LineService>();
        services.AddScoped<IEquipmentSystemService, EquipmentSystemService>();
        services.AddScoped<ISensorService, SensorService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IEquipmentStatusService, EquipmentStatusService>();
        
        // Plan generation strategies
        services.AddScoped<ISelectionTask, SelectionbyTypeAndCoverage>();
        services.AddScoped<ISelectionTask, SelectbyCriticality>();
        services.AddScoped<SelectFactory>();
        services.AddScoped<ISelectFactory, SelectFactory>();
        
        services.AddScoped<IPlansService, PlansService>();
        services.AddScoped<IAssigPlans, AssignationService>();
        services.AddScoped<IPlanExecutionService, PlanExecutionService>();
        services.AddScoped<IPlanValidationService, PlanValidationService>();
        services.AddScoped<IReinspectionService, ReinspectionService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<ITaskBankService, TaskBankService>();
        services.AddScoped<ITelemetryService, TelemetryService>();

        return services;
    }
}
