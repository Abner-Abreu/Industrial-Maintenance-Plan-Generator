using Microsoft.AspNetCore.Http.HttpResults;
using IndustrialPlanGenerator.Web.Server.Auth;
using System.Security.Claims;
using IndustrialPlanGenerator.Services.Contracts.Validations;


public static class PlanValidationEndpoints
{
    public static IEndpointRouteBuilder MapPlanValidationEndpoints (this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");
        var planes = api.MapGroup("/planes");

        // VAL-1: POST /api/planes/{id}/validaciones
        planes.MapPost("/{id:guid}/validaciones", ValidatePlan)
        .WithName("ValidatePlan")
        .WithSummary("Create a validation for a plan")
        .Produces<ValidationDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Technician, Policies.PlantManager));

        // VAL-2: GET /api/validaciones [PDF]
        api.MapGet("/validaciones", GetValidations)
        .WithName("ValidationFilter")
        .WithSummary("Get validations with filter params")
        .Produces<List<ValidationDto>>(StatusCodes.Status200OK)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Technician, Policies.PlantManager, Policies.Administrator));

        return app;
    }

    /// <summary>
    /// Create a validation of a plan
    /// </summary>
    /// <param name="id"> Plan's Id</param>
    /// <param name="user"> user info</param>
    /// <param name="validinfo"> Information abaut the validation</param>
    /// <param name="service"> Interface that implement the logic of Validation</param>
    /// <returns> Http results: Ok (with the info of the validation), UnprocessableEntity (if the user try to validate his plan or the plan's state is not generate or the validation refuze the plan without observations), Unauthorized (If tech dont have permission to validate in this line), NotFound (if plan wasn't found)</returns>
    private static async Task<Results<Created<ValidationDto>, UnprocessableEntity, UnauthorizedHttpResult, NotFound>> ValidatePlan(Guid id, ClaimsPrincipal user, ValidCreateDto validinfo, IPlanValidationService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        ValidUserTechinfo userInfo= new ValidUserTechinfo(user.IsInRole(Policies.Technician),userId);

        var (result, validateSelf, noGeneratePlan, NonCriteria, NonValidwithoutComments, NotFound, notValidPermiss) = await service.ValidatePlan(id, userInfo, validinfo);
        if (NotFound)
        {
            return TypedResults.NotFound();
        }
        else if(validateSelf || noGeneratePlan || NonCriteria || NonValidwithoutComments)
        {
            return TypedResults.UnprocessableEntity();
        }
        else if (notValidPermiss)
        {
            return TypedResults.Unauthorized();
        }
        return TypedResults.Created("", result);
    }


    /// <summary>
    /// Get Validations using filter parameters
    /// </summary>
    /// <param name="user"> Information of the user</param>
    /// <param name="filter">Filter parameters</param>
    /// <param name="service"> Interface that implement the logic of Validation</param>
    /// <returns> Http results: Ok (with a list of validations), Unauthorized (if user id wasm't found)</returns>
    private static async Task<Results<Ok<List<ValidationDto>>, UnauthorizedHttpResult>> GetValidations(ClaimsPrincipal user, [AsParameters] ValidFilterDto filter, IPlanValidationService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        ValidUserTechinfo userInfo= new ValidUserTechinfo(user.IsInRole(Policies.Technician),userId);

        List<ValidationDto> result = await service.GetValidations(userInfo, filter);
        return TypedResults.Ok(result);
    }

}