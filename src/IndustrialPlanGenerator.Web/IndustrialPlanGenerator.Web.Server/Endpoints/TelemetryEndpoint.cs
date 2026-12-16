using Microsoft.AspNetCore.Http.HttpResults;
using IndustrialPlanGenerator.Web.Server.Auth;
using System.Security.Claims;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.TaskBank;
using IndustrialPlanGenerator.Services.Contracts.Telemetry;


public static class TelemetryEndpoints
{
    public static IEndpointRouteBuilder MapTelemetryEndpoints (this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");
        var telemetria = api.MapGroup("/telemetria");

        // TEL-1: POST /api/telemetria/lecturas
        telemetria.MapPost("/lecturas", InsertSensorReadings)
        .WithName("InsertTelemetryReadings")
        .WithSummary("Insertar Lecturas de un sensor.")
        .Produces<TelemetryCallBackDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .AllowAnonymous();  // Maneja su propia autenticación por cabecera de API Key
        
        // TEL-2: GET /api/telemetria/agregado [PDF]
        telemetria.MapGet("/agregado", GetTelemetryAggregates)
        .WithName("GetTelemetryAggregates")
        .WithSummary("Obtener agregados de los sensores.")
        .Produces<TelemetryAggregatesInfoDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Technician, Policies.Administrator, Policies.PlantManager, Policies.Operator));

        return app;
    }


    /// <summary>
    /// Insertar lecturas de los sensores a la DB
    /// </summary>
    /// <param name="readings"> lecturas obtenidas</param>
    /// <param name="service"> servicio de Telemetria</param>
    /// <param name="context"> contexto http para la autentificacion (clave de API de la Planta)</param>
    /// <returns> Resultados de la inserccion</returns>
    private static async Task<Results<Ok<TelemetryCallBackDto>, UnauthorizedHttpResult>> InsertSensorReadings(TelemetryReadingDto readings, ITelemetryService service, HttpContext context)
    {
        // Autenticación especial
        if (!context.Request.Headers.TryGetValue("X-Plant-ApiKey", out var apiKey))
        {
            return TypedResults.Unauthorized();
        }
        
        TelemetryCallBackDto result = await service.InsertTelemetryReadings(readings);

        return TypedResults.Ok(result);
    }


    /// <summary>
    /// Obtener agregados de los sensores
    /// </summary>
    /// <param name="id"> id del sensor</param>
    /// <param name="name"> nombre del sensor</param>
    /// <param name="lineId"> id de la linea</param>
    /// <param name="start"> Tiempo de inicio del muestreo (ISO 8601)</param>
    /// <param name="finish"> Tiempo final del muestreo (ISO 8601)</param>
    /// <param name="granularity"> granularidad (hour, day, week, month)</param>
    /// <param name="type"> tipo de sensor (opcional)</param>
    /// <param name="user"> usuario</param>
    /// <param name="service"> servicio de Telemetria</param>
    /// <returns></returns>
    private static async Task<Results<Ok<TelemetryAggregatesInfoDto>, UnauthorizedHttpResult>> GetTelemetryAggregates(
        Guid id, string name, Guid lineId, DateTime start, DateTime finish, 
        string granularity, SensorType? type, ClaimsPrincipal user, ITelemetryService service)
    {
        // Parse granularity
        var gran = new TelemetryGranularity(
            hour: granularity?.Equals("hour", StringComparison.OrdinalIgnoreCase) ?? false,
            day: granularity?.Equals("day", StringComparison.OrdinalIgnoreCase) ?? false,
            week: granularity?.Equals("week", StringComparison.OrdinalIgnoreCase) ?? false,
            month: granularity?.Equals("month", StringComparison.OrdinalIgnoreCase) ?? false
        );

        var parameters = new TelemetryAggregateParamsDto(id, name, lineId, start, finish, gran, type);
        var (Informacion, Unauthorized) = await service.GetTelemetryAggregates(parameters, user);
        
        if(Unauthorized)
        {
            return TypedResults.Unauthorized();
        }
        return TypedResults.Ok(Informacion);
    }

}