using Microsoft.AspNetCore.Http.HttpResults;
using IndustrialPlanGenerator.Web.Server.Auth;
using System.Security.Claims;
using IndustrialPlanGenerator.Services.Contracts.Plans;


public static class PlansEndpoints
{
    public static IEndpointRouteBuilder MapPlansEndpoints (this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");
        var planes = api.MapGroup("/planes");
        
        // PLN-1: POST /api/planes/previsualizar
        planes.MapPost("/previsualizar", PreviewPlans)
        .WithName("PrevPlan")
        .WithSummary("Get sorted tasks and criterias in a line.")
        .Produces<GetPreviewInfo>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Technician));

        // PLN-2: POST /api/planes
        planes.MapPost("/", CreatePlan)
        .WithName("CreatePlan")
        .WithSummary("Create a plan with it's parameters and criterias.")
        .Produces<PlanDto>(StatusCodes.Status201Created)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Technician));

        // PLN-3: GET /api/planes [PDF]
        planes.MapGet("/", FilterPlans)
        .WithName("FilterPlans")
        .WithSummary("Filter plans with parameters.")
        .Produces<List<PlanDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Technician, Policies.PlantManager, Policies.Administrator));
        
        // PLN-4: GET /api/planes/{id} [PDF]
        planes.MapGet("/{id:guid}", ViewPlan)
        .WithName("ViewPlan")
        .WithSummary("View information abaut an specific Maintenance Plan.")
        .Produces<PlanViewDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Technician, Policies.PlantManager, Policies.Administrator, Policies.Operator));

        // PLN-5: GET /api/planes/{id}/trazabilidad
        planes.MapGet("/{id:guid}/trazabilidad", TrazabilityPlan)
        .WithName("TrazabilityPlan")
        .WithSummary("Get the full history of a Maintenance Plan.")
        .Produces<PlanTrazabilityDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Technician, Policies.PlantManager, Policies.Administrator));

        return app;
    }


    /// <summary>
    /// Information abaut a preview of a plan
    /// </summary>
    /// <param name="user"> Info of the user</param>
    /// <param name="planinfo"> plan's data</param>
    /// <param name="service"> Interface that implement the logic of Plans</param>
    /// <returns> Http results: Ok (with the info of the previsualization), Unauthorized (if Tech isn't authorized), UnprocessableEntity (If there are not tasks in that line), BadRequest (if parameters or total tasks are incorrects)</returns>
    private static async Task<Results<Ok<GetPreviewInfo>, BadRequest, UnprocessableEntity, UnauthorizedHttpResult>> PreviewPlans(ClaimsPrincipal user, PlanPrevDto planinfo, IPlansService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        PlanUserTechInfo userInfo= new PlanUserTechInfo(user.IsInRole(Policies.Technician),userId);

        var (result, notAuth, noTasks, badrequest) = await service.PreviewPlan(userInfo, planinfo);
        if (notAuth)
        {
            return TypedResults.Unauthorized();
        }
        else if (noTasks)
        {
            return TypedResults.UnprocessableEntity();
        }
        else if (badrequest)
        {
            return TypedResults.BadRequest();
        }

        return TypedResults.Ok(result);
    }


    /// <summary>
    /// Create a plan with it's tasks, parameters and criterias
    /// </summary>
    /// <param name="user"> Info of the user</param>
    /// <param name="planinfo"> plan's data</param>
    /// <param name="service"> Interface that implement the logic of Plans</param>
    /// <returns> Http results: Created (with the info of the plan), Unauthorized (if Tech isn't authorized), UnprocessableEntity (If there are not tasks in that line), BadRequest (if parameters or total tasks are incorrects)</returns></returns>
    private static async Task<Results<Created<PlanDto>, BadRequest, UnprocessableEntity, UnauthorizedHttpResult>> CreatePlan(ClaimsPrincipal user, PlanPrevDto planinfo, IPlansService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        PlanUserTechInfo userInfo= new PlanUserTechInfo(user.IsInRole(Policies.Technician),userId);

        var (result, notAuth, noTasks, badRequest) = await service.CreatePlan(userInfo, planinfo);
        if (notAuth)
        {
            return TypedResults.Unauthorized();
        }
        else if (noTasks)
        {
            return TypedResults.UnprocessableEntity();
        }
        else if(badRequest){
            return TypedResults.BadRequest();
        }
        return TypedResults.Created("", result);
    }


    /// <summary>
    /// Filter Maintenance Plans
    /// </summary>
    /// <param name="user"> User info</param>
    /// <param name="filter"> filter parameters</param>
    /// <param name="service"> Interface that implement the logic of Plans</param>
    /// <returns> Http results: Ok (Leaked Plans), Unauthorized (If tech want get a plan in an unauthorized line)</returns>
    private static async Task<Results<Ok<List<PlanDto>>, UnauthorizedHttpResult>> FilterPlans(ClaimsPrincipal user, [AsParameters] PlanFilterDto filter, IPlansService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        PlanUserTechInfo userInfo= new PlanUserTechInfo(user.IsInRole(Policies.Technician),userId);

        var (result, unauthorized) = await service.FilterPlans(userInfo, filter);

        if (unauthorized)
        {
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(result);
    }


    /// <summary>
    /// Get a Maintenance Plan by Id
    /// </summary>
    /// <param name="id"> Plan's Id</param>
    /// <param name="user"> user Info</param>
    /// <param name="service"> Interface that implement the logic of Plans</param>
    /// <returns> Http results: Ok (The information of a plan), NotFound (if there is not a plan with this id), Unauthorized (if tech want get a plan in an unauthorized line)</returns>
    private static async Task<Results<Ok<PlanViewDto>,NotFound, UnauthorizedHttpResult>> ViewPlan(Guid id, ClaimsPrincipal user, IPlansService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        PlanViewUserInfo userInfo= new PlanViewUserInfo(user.IsInRole(Policies.Technician), user.IsInRole(Policies.Operator),userId);

        var (result, notFound, unauthorized) = await service.ViewPlan(id, userInfo);
        if(notFound)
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
    /// Get the history of a Maintenance Plan
    /// </summary>
    /// <param name="id"> Plan's id</param>
    /// <param name="service"> Interface that implement the logic of Plans</param>
    /// <returns> Http results: Ok (History of the plan), NotFound (if there is not a plan with this id)</returns>
    private static async Task<Results<Ok<PlanTrazabilityDto>, NotFound>> TrazabilityPlan(Guid id, IPlansService service)
    {
        var (result, notFound) = await service.TrazabilityPlan(id);
        if(notFound)
        {
            return TypedResults.NotFound();
        }
        return TypedResults.Ok(result);
    }

}