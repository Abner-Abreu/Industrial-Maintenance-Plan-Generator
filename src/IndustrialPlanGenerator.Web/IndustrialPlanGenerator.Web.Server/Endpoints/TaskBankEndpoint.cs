using Microsoft.AspNetCore.Http.HttpResults;
using IndustrialPlanGenerator.Web.Server.Auth;
using System.Security.Claims;
using IndustrialPlanGenerator.Services.Contracts.TaskBank;


public static class TaskBankEndpoints
{
    public static IEndpointRouteBuilder MapTaskBankEndpoints (this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");
        var tareas = api.MapGroup("/tareas");

        // TAR-1: GET /api/tareas
        tareas.MapGet("/", GetTaskwithFilter)
        .WithName("GetTaskWithFilters")
        .WithSummary("Get a list of tasks that complains with the filters parameters.")
        .Produces<List<TaskDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Technician, Policies.PlantManager, Policies.Administrator));

        // // TAR-2: GET /api/tareas/{id}
        tareas.MapGet("/{id:guid}", GetTaskbyId)
        .WithName("GetTaskbyId")
        .WithSummary("Get a task by id.")
        .Produces<TaskDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Technician, Policies.PlantManager, Policies.Administrator));

        // TAR-3: POST /api/tareas
        tareas.MapPost("/", CreateTask)
        .WithName("CreateTask")
        .WithSummary("Create a new task")
        .Produces<TaskDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Technician));

        // TAR-4: PUT /api/tareas/{id}
        tareas.MapPut("/{id:guid}", ReclassifyTask)
        .WithName("ReclassifyTask")
        .WithSummary("Reclassify a task")
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Technician));
        
        // TAR-5: GET /api/tareas/duplicados
        tareas.MapGet("/duplicados", ViewDuplicates)
        .WithName("ViewDuplicatesTasks")
        .WithSummary("Get duplicates tasks")
        .Produces<List<TaskDto>>(StatusCodes.Status200OK)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Administrator));
        
        // TAR-6: PUT /api/tareas/{id}/marcar-duplicada
        tareas.MapPut("/{id:guid}/marcar-duplicada", MarkDuplicates)
        .WithName("MarkDuplicatesTasks")
        .WithSummary("Mark a task as duplicate")
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .RequireAuthorization(policy => policy.RequireRole(Policies.Administrator));

        return app;
    }


    /// <summary>
    /// Call the Service of Tasks Bank to obtain information of tasks that complain with certain properties
    /// </summary>
    /// <param name="user"> Info of the user</param>
    /// <param name="filter"> Parameters to filter</param>
    /// <param name="service"> Interface that implement the logic of Tasks Bank</param>
    /// <returns> `Http results: Ok (with a list of tasks), Unauthorized (if Tech want see tasks that he can't)</returns>
    private static async Task<Results<Ok<List<TaskDto>>, UnauthorizedHttpResult>> GetTaskwithFilter(ClaimsPrincipal user, [AsParameters] TaskFilterDto filter, ITaskBankService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        TaskUserTechInfo userInfo = new TaskUserTechInfo(user.IsInRole(Policies.Technician),userId);

        var (result, notAuthorized) = await service.FilterTasks(userInfo, filter);
        if (notAuthorized)
        {
            return TypedResults.Unauthorized();
        }
        return TypedResults.Ok(result);
    }


    /// <summary>
    /// Call the Service of Tasks Bank to obtain information of a task by Id
    /// </summary>
    /// <param name="user"> Info of the user</param>
    /// <param name="id"> Identifier of the task</param>
    /// <param name="service"> Interface that implement the logic of Tasks Bank</param>
    /// <returns> Http results: Ok (with the task), NotFound (if there is not a task with that id),  Unauthorized (if Tech want see tasks that he can't)</returns>
    private static async Task<Results<Ok<TaskDto>, NotFound, UnauthorizedHttpResult>> GetTaskbyId(Guid id, ClaimsPrincipal user, ITaskBankService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }
        
        TaskUserTechInfo userInfo = new TaskUserTechInfo(user.IsInRole(Policies.Technician),userId);

        var (result, notFound, notAuthorized) = await service.GetTaskbyId(userInfo, id);
        if(notFound || result == null)
        {
            return TypedResults.NotFound();
        }
        else if (notAuthorized)
        {
            return TypedResults.Unauthorized();
        }
        return TypedResults.Ok(result);
    }


    /// <summary>
    /// Call the Service of Tasks Bank to create a new Maintenance Task.
    /// If there is a task witn the same parameters, return that task
    /// </summary>
    /// <param name="user"> Info of the user</param>
    /// <param name="info"> Information abaut the new task</param>
    /// <param name="service"> Interface that implement the logic of Tasks Bank</param>
    /// <returns> Http results: Created (with the task), Conflict (if there is an equal task. Return the existent task),  Unauthorized (if Tech want create a task in a line that he can't), BadRequest (If the is not a system with this systemId)</returns>
    private static async Task<Results<Created<TaskDto>, Conflict<TaskDto>, UnauthorizedHttpResult, BadRequest>> CreateTask(ClaimsPrincipal user, TaskCreateDto info, ITaskBankService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }
        
        TaskUserTechInfo userInfo = new TaskUserTechInfo(user.IsInRole(Policies.Technician),userId);

        var (result, exist, notAuthorized, badRequest) = await service.CreateTask(userInfo, info);
        if (exist)
        {
            return TypedResults.Conflict(result);
        }
        else if (notAuthorized)
        {
            return TypedResults.Unauthorized();
        }
        else if (badRequest)
        {
            return TypedResults.BadRequest();
        }
        return TypedResults.Created("", result);
    }


    /// <summary>
    /// Call the Service of Tasks Bank to update an especific Maintenance Task.
    /// </summary>
    /// <param name="id"> task's id</param>
    /// <param name="user"> Info of the user</param>
    /// <param name="updates"> Parameters to update</param>
    /// <param name="service"> Interface that implement the logic of Tasks Bank</param>
    /// <returns> Http results: Ok, UnprocessableEntity (if the task is in a valid plan), NotFound (if there isn't a task with that id) , Unauthorized (if task don't own to the user or change the task line to an authorized one)</returns>
    private static async Task<Results<Ok, UnprocessableEntity, NotFound, UnauthorizedHttpResult>> ReclassifyTask(Guid id, ClaimsPrincipal user, TaskUpdateDto updates, ITaskBankService service)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? user.FindFirst("sub")?.Value;

        if(!Guid.TryParse(userIdClaim, out var userId))
        {
            return TypedResults.Unauthorized();
        }
        
        TaskUserTechInfo userInfo = new TaskUserTechInfo(user.IsInRole(Policies.Technician),userId);

        var (inValidPlan, notFound, notAuthorized) = await service.ReclassifyTask(id, userInfo, updates);
        if (inValidPlan)
        {
            return TypedResults.UnprocessableEntity();
        }
        else if (notFound){
            return TypedResults.NotFound();
        }
        else if (notAuthorized)
        {
            return TypedResults.Unauthorized();
        }
        return TypedResults.Ok();
    }


    /// <summary>
    /// Call the Service of Tasks Bank to obtain all the duplicates tasks
    /// </summary>
    /// <param name="service"> Interface that implement the logic of Tasks Bank</param>
    /// <returns> Http results: Ok (with all duplicates tasks)</returns>
    private static async Task<Ok<List<TaskDto>>> ViewDuplicates(ITaskBankService service)
    {
        List<TaskDto> result = await service.GetDuplicatesTasks();
        return TypedResults.Ok(result);
    }


    /// <summary>
    /// Call the Service of Tasks Bank to update the task's Status as Duplicated
    /// </summary>
    /// <param name="id"> Task id</param>
    /// <param name="service"> Interface that implement the logic of Tasks Bank</param>
    /// <returns> Http results: Ok, NotFound (if there is not a task with this id)</returns>
    private static async Task<Results<Ok, NotFound>> MarkDuplicates(Guid id, ITaskBankService service)
    {
        bool notFound = await service.MarkDuplicateTasks(id);
        if(notFound){
            return TypedResults.NotFound();
        }
        return TypedResults.Ok();
    }
}

