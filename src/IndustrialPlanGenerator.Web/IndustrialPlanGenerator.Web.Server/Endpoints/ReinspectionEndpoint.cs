using Microsoft.AspNetCore.Http.HttpResults;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Web.Server.Auth;
using System.Security.Claims;
using IndustrialPlanGenerator.Services.Contracts.Validations;
using IndustrialPlanGenerator.Services.Contracts.Reinspection;


public static class ReinspectionEndpoints
{
    public static IEndpointRouteBuilder MapReinspectionEndpoints (this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");
        var reinspecciones = api.MapGroup("/reinspecciones");

        // REI-1: POST /api/reinspecciones
        reinspecciones.MapPost("/", CreateReinspection)
        .WithName("CreateReinspection")
        .WithSummary("Create a reinspection")
        .Produces<ReinspectionDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Operator));
        
        // REI-2: GET /api/reinspecciones [PDF]
        reinspecciones.MapGet("/", GetReinspectionsFiltered)
        .WithName("GetReinspection")
        .WithSummary("Get a Reinspection")
        .Produces<List<ReinspectionDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Operator, Policies.Technician, Policies.PlantManager, Policies.Administrator));

        // REI-3: GET /api/reinspecciones/{id}
        reinspecciones.MapGet("/{id:guid}", GetReinspectionsbyId)
        .WithName("GetReinspectionbyId")
        .WithSummary("Get a reinspection by Id")
        .Produces<ReinspectionDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Operator, Policies.Technician, Policies.PlantManager, Policies.Administrator));
        
        // REI-4: PUT /api/reinspecciones/{id}/resultado
        reinspecciones.MapPost("/{id:guid}/resultado", PutManualResult)
        .WithName("CreateResults")
        .WithSummary("Update a reinspection with it's result")
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Technician));

        // REI-5: PUT /api/reinspecciones/{id}/estado
        reinspecciones.MapPut("/{id:guid}/estado", PutProgress)
        .WithName("UpdateReinspectionStatus")
        .WithSummary("Update the state of a reinspection")
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Technician));

        return app;
    }


    /// <summary>
    /// Create a reinspection
    /// </summary>
    /// <param name="user"> user info</param>
    /// <param name="reinspecciondata"> Information of the Reinspection</param>
    /// <param name="service"> Interface that implement the logic of Reinspections</param>
    /// <returns> Http Results: Created (dates of the reinspection), unprocessableEntity (if operator dont belong execution or the tech was not authorized in this line), NotFound(if execution or task wasn't found), Unauthorized (if wasn't found the user id)</returns>
    private static async Task<Results<Created<ReinspectionDto>, UnprocessableEntity, NotFound, UnauthorizedHttpResult>> CreateReinspection(ClaimsPrincipal user, ReinspectionCreateDto reinspectiondata, IReinspectionService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        var (result, notBelongExec, techUnauthorize, notFound) = await service.GenerateReinspection(reinspectiondata, userId);

        if (notFound)
        {
            return TypedResults.NotFound();
        }
        else if (notBelongExec || techUnauthorize)
        {
            TypedResults.UnprocessableEntity();
        }

        return TypedResults.Created("", result);
    }


    /// <summary>
    /// Get inspection by Filter
    /// </summary>
    /// <param name="user"> User info</param>
    /// <param name="filter"> filter</param>
    /// <param name="service"> Interface that implement the logic of Reinspections</param>
    /// <returns> Http Results: Ok (with a list of reinspections), Unauthorized (if can not get the user id)</returns>
    private static async Task<Results<Ok<List<ReinspectionDto>>, UnauthorizedHttpResult>> GetReinspectionsFiltered(ClaimsPrincipal user, [AsParameters] ReinspectionFilterDto filter, IReinspectionService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        ReinspectionUserInfo userInfo= new ReinspectionUserInfo(user.IsInRole(Policies.Technician), user.IsInRole(Policies.Operator),userId);

        List<ReinspectionDto> result = await service.GetReinspections(userInfo, filter);
        return TypedResults.Ok(result);
    }


    /// <summary>
    /// Get Reinspection by Id
    /// </summary>
    /// <param name="id"> Reinspection Id</param>
    /// <param name="user"> User info</param>
    /// <param name="service"> Interface that implement the logic of Reinspections</param>
    /// <returns> Http Results: Ok (the reinspection), NotFound (reinspection not found), Unauthorized (was not obtain user Id)</returns>
    private static async Task<Results<Ok<ReinspectionDto>, NotFound, UnauthorizedHttpResult>> GetReinspectionsbyId(Guid id, ClaimsPrincipal user, IReinspectionService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        ReinspectionUserInfo userInfo= new ReinspectionUserInfo(user.IsInRole(Policies.Technician), user.IsInRole(Policies.Operator),userId);

        var (result, notFound, Unauthorized) = await service.GetReinspectionsbyId(id, userInfo);
        if (notFound)
        {
            return TypedResults.NotFound();
        }
        else if (Unauthorized)
        {
            return TypedResults.Unauthorized();
        }
        return TypedResults.Ok(result);
    }


    /// <summary>
    /// Insert result of a reinspection
    /// </summary>
    /// <param name="id"> reinspection's Id</param>
    /// <param name="user"> user info</param>
    /// <param name="result"> manual result</param>
    /// <param name="service"> Interface that implement the logic of Reinspections</param>
    /// <returns> Http Results: Ok (sucefully), Unauthorized (If tech was the support tech or was unauthorized), NotFound (reinspection was not found)</returns>
    private static async Task<Results<Ok, UnauthorizedHttpResult, NotFound>> PutManualResult(Guid id, ClaimsPrincipal user, ReinspectionResultDto result, IReinspectionService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        ReinspectionUserInfo userInfo= new ReinspectionUserInfo(user.IsInRole(Policies.Technician), user.IsInRole(Policies.Operator),userId);

        var (NotFound, Unauthorized) = await service.PutReinspectionResult(id, userInfo, result);
        if (NotFound)
        {
            return TypedResults.NotFound();
        }
        if (Unauthorized)
        {
            return TypedResults.Unauthorized();
        }
        return TypedResults.Ok();
    }

    /// <summary>
    /// Update the state of a reinspection
    /// </summary>
    /// <param name="id"> reinspection's Id</param>
    /// <param name="status"> target status, bound from the query (only one step forward: Pending to InProgress, InProgress to Completed)</param>
    /// <param name="service"> Interface that implement the logic of Reinspections</param>
    /// <returns> Http Results: Ok (sucefully), Unauthorized (If tech was the support tech or was unauthorized), NotFound (reinspection was not found), UnprocessableEntity (reinspection status is not compatible with the request)</returns>
    private static async Task<Results<Ok, UnauthorizedHttpResult, NotFound, UnprocessableEntity>> PutProgress(Guid id, ReinspectionStatus status, IReinspectionService service)
    {

        var (NotFound, Unauthorized, unprocessableEntity) = await service.PutReinspectionStatus(id, status);
        if (NotFound)
        {
            return TypedResults.NotFound();
        }
        if (Unauthorized)
        {
            return TypedResults.Unauthorized();
        }
        else if (unprocessableEntity)
        {
            return TypedResults.UnprocessableEntity();
        }
        return TypedResults.Ok();
    }


}