using Microsoft.AspNetCore.Http.HttpResults;
using IndustrialPlanGenerator.Web.Server.Auth;
using System.Security.Claims;
using IndustrialPlanGenerator.Services.Contracts.Reports;


public static class ReportEndpoints
{
    public static IEndpointRouteBuilder MapReportEndpoints (this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");
        var reportes = api.MapGroup("/reportes").RequireAuthorization(policy => policy.RequireRole(Policies.Technician, Policies.PlantManager, Policies.Administrator));

        // REP-1: GET /api/reportes/planes-generados?lineaId= [PDF]
        reportes.MapGet("/planes-generados", ReportGetGeneratedPlans)
        .WithName("GetReportofPlans")
        .WithSummary("Get report of plans and parameters in a line")
        .Produces<List<ReportPlanParametersDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        // REP-2: GET /api/reportes/tareas-mas-ejecutadas?lineaId=&top= [PDF]
        reportes.MapGet("/tareas-mas-ejecutadas", ReportMoreExecTask)
        .WithName("ReportMoreExecTask")
        .WithSummary("Get report of more executed tasks")
        .Produces<List<ReportTasksDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        // REP-3: GET /api/reportes/planes-validados?revisorId= [PDF]
        reportes.MapGet("/planes-validados", ReportValidPlans)
        .WithName("ValidatedPlans")
        .WithSummary("Get report of validated plans by a reviewer Id")
        .Produces<List<ReportPlanValidationDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        // REP-4: GET /api/reportes/desempeno-operarios?planId= [PDF]
        reportes.MapGet("/desempeno-operarios", ReportOpPerformance)
        .WithName("OperatorsPerformance")
        .WithSummary("Get employees performance")
        .Produces<List<ReportOperatorPerformanceDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        // REP-5: GET /api/reportes/comparativa-planes?lineaIds=1,2,3 [PDF]
        reportes.MapGet("/comparativa-planes", GetComparationInLines)
        .WithName("ComparativeinLines")
        .WithSummary("Compare plans in diferents lines")
        .Produces<List<ReportComparativaPlanDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        // REP-6: GET /api/reportes/correlacion-criticidad?lineaId= [PDF]
        reportes.MapGet("/correlacion-criticidad", GetCorrelation)
        .WithName("Correlation-Criticality")
        .WithSummary("Get correlation agains perfomance and criticality")
        .Produces<List<ReportLineAvgPerfDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        // REP-7: GET /api/reportes/tareas-incumplidas?lineaId=&top=10 [PDF]
        reportes.MapGet("/tareas-incumplidas", GetNonComplianceTasks)
        .WithName("NonComplienceTasks")
        .WithSummary("Get a report with the mosts incompliance task")
        .Produces<List<ReportNonComplianceTasksDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);
        
        // REP-8: GET /api/reportes/reinspeccion-vs-turno?lineaId= [PDF]
        reportes.MapGet("/reinspeccion-vs-turno", GetReinspectionVsTurn)
        .WithName("ReinspectionVsTurn")
        .WithSummary("Get relation again reinspections and turns")
        .Produces<List<ReportReinspection>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        return app;
    }


    /// <summary>
    /// Get a report of plans and parameters
    /// </summary>
    /// <param name="lineaId"> line id</param>
    /// <param name="user"> user info</param>
    /// <param name="service"> Interface that implement the logic of Report</param>
    /// <returns> HTTP Results: Ok(With the report), Unauthorized (if tech was not found or try to get the report in a unauthorized line) </returns>
    private static async Task<Results<Ok<List<ReportPlanParametersDto>>, UnauthorizedHttpResult>> ReportGetGeneratedPlans(Guid lineaId, ClaimsPrincipal user, IReportService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        ReportUserInfoDto userInfo= new ReportUserInfoDto(user.IsInRole(Policies.Technician),userId);

        var (report, techNoAuth) = await service.GetGeneratedPlans(lineaId, userInfo);
        
        if (techNoAuth)
        {
            return TypedResults.Unauthorized();
        }
        return TypedResults.Ok(report);
    }


    /// <summary>
    /// Get more executed tasks by line
    /// </summary>
    /// <param name="lineaId"> line id</param>
    /// <param name="user"> user info</param>
    /// <param name="service"> Interface that implement the logic of Report</param>
    /// <returns> HTTP Results: Ok(With the report), Unauthorized (if tech was not found or try to get the report in a unauthorized line) </returns>
    private static async Task<Results<Ok<List<ReportTasksDto>>, UnauthorizedHttpResult>> ReportMoreExecTask(Guid lineaId, int top, ClaimsPrincipal user, IReportService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        ReportUserInfoDto userInfo= new ReportUserInfoDto(user.IsInRole(Policies.Technician),userId);

        var (report, techNoAuth) = await service.GetMoreExecTasks(lineaId, top, userInfo);

        if (techNoAuth)
        {
            return TypedResults.Unauthorized();
        }
        return TypedResults.Ok(report);
    }


    /// <summary>
    /// Get plans by a Plant Manager id
    /// </summary>
    /// <param name="revisorId"> reviewer (Plant Manager id)</param>
    /// <param name="service"> Interface that implement the logic of Report</param>
    /// <returns> HTTP Results: Ok(With the report), Unauthorized (if tech was not found or try to get the report in a unauthorized line) </returns>
    private static async Task<Results<Ok<List<ReportPlanValidationDto>>, UnauthorizedHttpResult>> ReportValidPlans(Guid revisorId, ClaimsPrincipal user, IReportService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        ReportUserInfoDto userInfo= new ReportUserInfoDto(user.IsInRole(Policies.Technician),userId);

        var report = await service.GetValidPlans(revisorId, userInfo);
        
        return TypedResults.Ok(report);
    }


    /// <summary>
    /// Get performance of operators in a plan
    /// </summary>
    /// <param name="planId"> plan id</param>
    /// <param name="user"> user info</param>
    /// <param name="service"> Interface that implement the logic of Report</param>
    /// <returns> HTTP Results: Ok(With the report), Unauthorized (if tech was not found or try to get the report in a unauthorized line) </returns>
    private static async Task<Results<Ok<List<ReportOperatorPerformanceDto>>, UnauthorizedHttpResult>> ReportOpPerformance(Guid planId, ClaimsPrincipal user, IReportService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        ReportUserInfoDto userInfo= new ReportUserInfoDto(user.IsInRole(Policies.Technician),userId);

        var (report, techNoAuth) = await service.GetPerformance(planId, userInfo);
        
        if (techNoAuth)
        {
            return TypedResults.Unauthorized();
        }
        return TypedResults.Ok(report);
    }


    /// <summary>
    /// Compare plans in diferents lines (if is only 1 ids show information of that plan)
    /// </summary>
    /// <param name="lineaIds"> comma-separated list of line ids to compare</param>
    /// <param name="user"> user info</param>
    /// <param name="service"> Interface that implement the logic of Report</param>
    /// <returns> HTTP Results: Ok(With the report), Unauthorized (if tech was not found or try to get the report in a unauthorized line) </returns>
    private static async Task<Results<Ok<List<ReportComparativaPlanDto>>, UnauthorizedHttpResult>> GetComparationInLines(string lineaIds, ClaimsPrincipal user, IReportService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        ReportUserInfoDto userInfo= new ReportUserInfoDto(user.IsInRole(Policies.Technician),userId);

        // Parse comma-separated line IDs
        var lineaIdsList = string.IsNullOrWhiteSpace(lineaIds) 
            ? new List<Guid>() 
            : lineaIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(id => Guid.TryParse(id, out var guid) ? guid : Guid.Empty)
                .Where(g => g != Guid.Empty)
                .ToList();

        var (report, techNoAuth) = await service.GetPlansinLines(lineaIdsList, userInfo);
        
        if (techNoAuth)
        {
            return TypedResults.Unauthorized();
        }
        return TypedResults.Ok(report);
    }


    /// <summary>
    /// Get a correlation of performance and criticality
    /// </summary>
    /// <param name="lineaId"> line id</param>
    /// <param name="user"> user info</param>
    /// <param name="service"> Interface that implement the logic of Report</param>
    /// <returns> HTTP Results: Ok(With the report), Unauthorized (if tech was not found or try to get the report in a unauthorized line) </returns>
    private static async Task<Results<Ok<List<ReportLineAvgPerfDto>>, UnauthorizedHttpResult>> GetCorrelation(Guid lineaId, ClaimsPrincipal user, IReportService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        ReportUserInfoDto userInfo= new ReportUserInfoDto(user.IsInRole(Policies.Technician),userId);

        var (report, techNoAuth) = await service.GetCorrelation(lineaId, userInfo);
        
        if (techNoAuth)
        {
            return TypedResults.Unauthorized();
        }
        return TypedResults.Ok(report);
    }


    /// <summary>
    /// Get a report with tasks with the most incompliance rate
    /// </summary>
    /// <param name="lineaId"> line id</param>
    /// <param name="user"> user info</param>
    /// <param name="service"> Interface that implement the logic of Report</param>
    /// <returns> HTTP Results: Ok(With the report), Unauthorized (if tech was not found or try to get the report in a unauthorized line) </returns>
    private static async Task<Results<Ok<List<ReportNonComplianceTasksDto>>, UnauthorizedHttpResult>> GetNonComplianceTasks(Guid lineaId, ClaimsPrincipal user, IReportService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        ReportUserInfoDto userInfo= new ReportUserInfoDto(user.IsInRole(Policies.Technician),userId);

        var (report, techNoAuth) = await service.GetNonComplianceTasks(lineaId, userInfo);
        
        if (techNoAuth)
        {
            return TypedResults.Unauthorized();
        }
        return TypedResults.Ok(report);
    }


    /// <summary>
    /// Get report that compare the operators that make a reinspection request and the rest in the same turn
    /// </summary>
    /// <param name="lineaId"> line id</param>
    /// <param name="user"> user info</param>
    /// <param name="service"> Interface that implement the logic of Report</param>
    /// <returns> HTTP Results: Ok(With the report), Unauthorized (if tech was not found or try to get the report in a unauthorized line) </returns>
    private static async Task<Results<Ok<List<ReportReinspection>>, UnauthorizedHttpResult>> GetReinspectionVsTurn(Guid lineaId, ClaimsPrincipal user, IReportService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        ReportUserInfoDto userInfo= new ReportUserInfoDto(user.IsInRole(Policies.Technician),userId);

        var (report, techNoAuth) = await service.GetReinspVsTurn(lineaId, userInfo);
        
        if (techNoAuth)
        {
            return TypedResults.Unauthorized();
        }
        return TypedResults.Ok(report);
    }


}