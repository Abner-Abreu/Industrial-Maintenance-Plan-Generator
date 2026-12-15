using Microsoft.AspNetCore.Http.HttpResults;
using IndustrialPlanGenerator.Web.Server.Auth;
using System.Security.Claims;
using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Services.Contracts.PlanExec;


public static class PlanExecEndpoints
{
    public static IEndpointRouteBuilder MapPlanExecEndpoints (this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");
        var asignaciones = api.MapGroup("/asignaciones");



        // EJE-1: GET /api/mis-asignaciones?lineaId=
        api.MapGet("/mis-asignaciones", MyAssigs)
        .WithName("MyAssigs")
        .WithSummary("Get user assignation with his executions")
        .Produces<List<ExecProgressDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Operator));

        // EJE-2: GET /api/asignaciones/{id}
        asignaciones.MapGet("/{id:guid}", GetAssigbyId)
        .WithName("GetAssigbyId")
        .WithSummary("Get an assignation by Id and his executions")
        .Produces<List<PlanExecutionsDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Operator, Policies.Technician, Policies.Administrator, Policies.PlantManager));
        
        // EJE-3: POST /api/asignaciones/{id}/ejecuciones
        asignaciones.MapPost("/{id:Guid}/ejecuciones", CreateExec)
        .WithName("CreateExec")
        .WithSummary("Create an execution by an assignation")
        .Produces<PlanExecutionsDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Operator));
        
        
        return app;
    }

    /// <summary>
    /// Get an assignation and his progress
    /// </summary>
    /// <param name="lineaid"> line's Id</param>
    /// <param name="user"> user's info</param>
    /// <param name="service"> Interface that implement the logic of Executions</param>
    /// <returns> Http Results: Ok (List of assignation and progress), Unauthorized (if can't obtain user Id )</returns>
    public static async Task<Results<Ok<List<ExecProgressDto>>, UnauthorizedHttpResult>> MyAssigs(Guid? lineaid, ClaimsPrincipal user, IPlanExecutionService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        var result = await service.GetExecutionProgress(lineaid, userId);
        return TypedResults.Ok(result);
    }


    /// <summary>
    /// Get an assignation by Id and his executions
    /// </summary>
    /// <param name="id"> Assignation's id</param>
    /// <param name="user"> user info</param>
    /// <param name="service"> Interface that implement the logic of Executions</param>
    /// <returns> Http Results: Ok (List of executions of this assignations), NotFound (if assignation wasn't found), Unauthorized (if can't obtain user Id)</returns>
    public static async Task<Results<Ok<List<PlanExecutionsDto>>,NotFound, UnauthorizedHttpResult>> GetAssigbyId(Guid id, ClaimsPrincipal user, IPlanExecutionService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        ExecUserInfo userInfo= new ExecUserInfo(user.IsInRole(Policies.Technician), user.IsInRole(Policies.Operator), userId);

        var (result, notFound, unauthorized) = await service.GetExecutionById(id, userInfo);
        if (notFound)
        {
            return TypedResults.NotFound();
        }
        else if (unauthorized)
        {
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(result);
    }


    /// <summary>
    /// Make a register of an execution
    /// </summary>
    /// <param name="id"> assigment's id</param>
    /// <param name="execinfo"> execution's information</param>
    /// <param name="service"> Interface that implement the logic of Executions</param>
    /// <returns> Http Results: Created (If teh execution was sucessfully created), UnprocessableEntity< (If the assignation wasn't active, or task is not in the plan), Conflict (if task execution was registered previusly)</returns>
    public static async Task<Results<Created<PlanExecutionsDto>, UnprocessableEntity, Conflict>> CreateExec(Guid id, ExecCreateDto execinfo, IPlanExecutionService service)
    {
        var (result, NotAssig, NoTaskPlan, IsRegistered) = await service.CreateExecution(id, execinfo);

        if (NotAssig || NoTaskPlan)
        {
            return TypedResults.UnprocessableEntity();
        }
        else if (IsRegistered)
        {
            return TypedResults.Conflict();
        }
        return TypedResults.Created("", result);
    }

}

