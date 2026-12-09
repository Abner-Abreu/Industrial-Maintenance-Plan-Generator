using System.Security.Claims;
using IndustrialPlanGenerator.Services.Contracts.PlanExec;

public interface IPlanExecutionService
{
    /// <summary>
    /// Get the progress of the user's assignation 
    /// </summary>
    /// <param name="lineid"> line's Id (optional)</param>
    /// <param name="userId"> user id</param>
    /// <returns> Get the progress of the user assignation</returns>
    Task<List<ExecProgressDto>> GetExecutionProgress(Guid? lineid, Guid userId);


    /// <summary>
    /// Get the progress of the assignation by id
    /// </summary>
    /// <param name="id"> assignation's id</param>
    /// <param name="userInfo"> user's Info</param>
    /// <returns> get the progres of the assignation, boolean notFoun (if assignation wasn't found)</returns>
    Task<(List<PlanExecutionsDto> executions, bool notFound, bool unauthorized)> GetExecutionById(Guid id, ExecUserInfo userInfo);


    /// <summary>
    /// Register the execution of a task
    /// </summary>
    /// <param name="assignationId"> assignation's id</param>
    /// <param name="execinfo"> execution's information</param>
    /// <returns> Get that execution, NotAssig (if assignation wasn't active), NoTaskPlan (if task doesn't own to the plan), IsRegistered (if task was registered)</returns>
    Task<(PlanExecutionsDto? execution, bool NotAssig, bool NoTaskPlan, bool IsRegistered)> CreateExecution(Guid assignationId, ExecCreateDto execinfo);

}