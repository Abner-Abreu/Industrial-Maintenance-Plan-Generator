using System.Security.Claims;
namespace IndustrialPlanGenerator.Services.Contracts.TaskBank;

public interface ITaskBankService
{
    /// <summary>
    /// Analize the tasks to obtain a list that complain with the parameters in filter
    /// The Techs only can see Task that have equal line as the Tech
    /// </summary>
    /// <param name="filter"> Parameters to filter</param>
    /// <returns> A list of leaked tasks, with an authorization boolean</returns>
    Task<(List<TaskDto> tasks, bool notAuthorized)> FilterTasks(TaskFilterDto filter);

    /// <summary>
    /// Get a Maintenance Task by Id
    /// </summary>
    /// <param name="id"> Task's id</param>
    /// <returns> The Maintenance Task with this Id, a notFound boolean, an authorization boolean</returns>
    Task<(TaskDto? result, bool notFound, bool notAuthorized)> GetTaskbyId(Guid id);

    /// <summary>
    /// Check tasks with the same parameters. If there is no one equal create a new Maintenance Task
    /// </summary>
    /// <param name="taskinfo"> information of the new Maintenance Task</param>
    /// <returns>  The new Maintenance Task (or an equal existent tasks), an existence boolean (if exist a similar task), an authorization boolean (create a task in an unauthorized line)</returns>
    Task<(TaskDto? result, bool exist, bool notAuthorized, bool badRequest)> CreateTask(TaskCreateDto taskinfo);

    /// <summary>
    /// Allow the technician reclassify a task that he created
    /// </summary>
    /// <param name="id"> task's id</param>
    /// <param name="updates"> Parameters that the tech want update</param>
    /// <returns> A touple of booleans: inValidPlan (indicate if the task is in a valid plan), notFound (there is not a task with this id), notAuthorized (the task was not created by the user or want update his line to an unauthorized one)</returns>
    Task<(bool inValidPlan, bool notFound, bool notAuthorized)> ReclassifyTask(Guid id, TaskUpdateDto updates);

    /// <summary>
    /// Obtain All duplicates tasks (Considered duplicates if has equal description, systemId, type and criticality)
    /// </summary>
    /// <returns> Get a list with the information of the duplicates tasks</returns>
    Task<List<TaskDto>> GetDuplicatesTasks();

    /// <summary>
    /// Update the maintenance task's status as duplicated
    /// </summary>
    /// <param name="id"> task id</param>
    /// <returns> Verification boolean: notFound (if there is not tasks with that id)</returns>
    Task<bool> MarkDuplicateTasks(Guid id);
}