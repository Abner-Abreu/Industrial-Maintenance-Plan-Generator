using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
namespace IndustrialPlanGenerator.Services.Contracts.PlanExec;


// PlanExecution-1

/// <summary>
/// Save informations of an assignation
/// </summary>
/// <param name="id"> assignation's id</param>
/// <param name="planId"> plan's Id</param>
/// <param name="date"> creation date</param>
public sealed record MyAssigDto(Guid id, Guid planId, DateOnly date);

/// <summary>
/// Get information abaut a task
/// </summary>
/// <param name="id"> task's id</param>
/// <param name="description"> task's description</param>
/// <param name="criticality"> task's criticality</param>
/// <param name="systemId"> task's system id</param>
public sealed record ExecTaskDto(Guid id, string description, Criticality criticality, Guid systemId);

/// <summary>
/// Information abaut an execution
/// </summary>
/// <param name="id"> execution id</param>
/// <param name="taskId"> task's id</param>
/// <param name="compliance"> compliance boolean</param>
/// <param name="comments"> observations of the execution</param>
/// <param name="date"> date when the task was executed</param>
public sealed record PlanExecutionsDto(Guid id, ExecTaskDto task, bool compliance, string? comments, DateOnly date);
/// <summary>
/// Save assignations and the progress of this
/// </summary>
/// <param name="Plans"> Assigned plans (Have tasks)</param>
/// <param name="Execution"> Execution of that tasks (Progress)</param>
public sealed record ExecProgressDto(MyAssigDto assignation, List<PlanExecutionsDto> executions);





// PlanExecution-2

/// <summary>
/// Save the user information
/// </summary>
/// <param name="isTech"> Boolean that say if user is a tech</param>
/// <param name="isOperator"> Boolean that say if user is a operator</param>
/// <param name="userId"> user's Id</param>
public sealed record ExecUserInfo(bool isTech, bool isOperator, Guid userId);





// PlanExecution-3

/// <summary>
/// Entry log of the executon of the task
/// </summary>
/// <param name="taskId"> task's id</param>
/// <param name="fulfilled"> boolean that say if task was complete</param>
/// <param name="comments"> Observations</param>
public sealed record ExecCreateDto(Guid taskId, bool fulfilled, string comments);