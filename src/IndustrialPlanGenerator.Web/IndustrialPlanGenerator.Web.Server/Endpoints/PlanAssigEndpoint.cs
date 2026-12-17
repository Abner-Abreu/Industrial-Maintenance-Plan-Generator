using Microsoft.AspNetCore.Http.HttpResults;
using IndustrialPlanGenerator.Web.Server.Auth;
using System.Security.Claims;
using IndustrialPlanGenerator.Services.Contracts.PlanAssig;


public static class PlanAssigEndpoints
{
    public static IEndpointRouteBuilder MapPlanAssigEndpoints (this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");
        var asignaciones = api.MapGroup("/asignaciones");

        // ASG-1: POST /api/asignaciones
        asignaciones.MapPost("/", CreateAssig)
        .WithName("CreateAssig")
        .WithSummary("Create an assignation")
        .Produces<AssignationDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Administrator, Policies.PlantManager));
        
        // ASG-2: DELETE /api/asignaciones/{id}/cancelar
        asignaciones.MapPost("/{id:guid}/cancelar", CancelAssig)
        .WithName("CancelAssig")
        .WithSummary("Cancel an assignation")
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Administrator, Policies.PlantManager));
        
        // ASG-3: GET /api/asignaciones [PDF]
        asignaciones.MapGet("/", GetAssig)
        .WithName("GetAssig")
        .WithSummary("Get assignations by filter")
        .Produces<List<AssignationDto>>(StatusCodes.Status200OK)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Administrator, Policies.PlantManager, Policies.Technician));
        
        return app;
    }

    /// <summary>
    /// Create an assignation
    /// </summary>
    /// <param name="assig"> Data of the assignation</param>
    /// <param name="service"> Interface that implement the logic of Assignations</param>
    /// <returns> Http results: Create (Data of the new assignation), UnprocessableEntity (if plan isn't valid or operator don't belong to this line), Conflic (If is a double assignation), NotFound (if Operator or Plan wasn't found)</returns>
    private static async Task<Results<Created<AssignationDto>, UnprocessableEntity, Conflict, NotFound>> CreateAssig(AssignationCreateDto assig, IAssigPlans service)
    {
        var (result, IsNotValid, notBelongLine, IsDouble, NotFound) = await service.CreateAssig(assig);

        if (NotFound)
        {
            return TypedResults.NotFound();
        }
        else if (IsNotValid || notBelongLine)
        {
            return TypedResults.UnprocessableEntity();
        }
        else if (IsDouble)
        {
            return TypedResults.Conflict();
        }
        else
        {
            return TypedResults.Created("", result);
        }
    }


    /// <summary>
    /// Cancel an assignation
    /// </summary>
    /// <param name="id"> asignation's id</param>
    /// <param name="service"> Interface that implement the logic of Assignations</param>
    /// <returns> Http results: Ok (Complete), NotFound (assignation wasn't found)</returns>
    private static async Task<Results<Ok,NotFound>> CancelAssig(Guid id, IAssigPlans service)
    {
        bool notFoundAssig = await service.CancelAssig(id);
        if (notFoundAssig)
        {
            return TypedResults.NotFound();
        }
        return TypedResults.Ok();
    }


    /// <summary>
    /// Get assignations with filter
    /// </summary>
    /// <param name="user"> user information</param>
    /// <param name="filter"> Filter parameters</param>
    /// <param name="service"> Interface that implement the logic of Assignations</param>
    /// <returns> Leaked assignations</returns>
    private static async Task<Results<Ok<List<AssignationDto>>, UnauthorizedHttpResult>> GetAssig(ClaimsPrincipal user, [AsParameters] AssignationFilterDto filter, IAssigPlans service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        AssigUserInfo userInfo= new AssigUserInfo(user.IsInRole(Policies.Technician),userId);

        var (result, unauthorized) = await service.GetAssig(userInfo, filter);
        if (unauthorized)
        {
            return TypedResults.Unauthorized();
        }
        return TypedResults.Ok(result);
    }

}