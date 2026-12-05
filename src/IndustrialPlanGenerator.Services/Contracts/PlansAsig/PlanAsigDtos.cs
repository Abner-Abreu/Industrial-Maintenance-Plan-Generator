using IndustrialPlanGenerator.Domain.Entities;
namespace IndustrialPlanGenerator.Services.Contracts.PlanAssig;


//PlanAssigment-1

/// <summary>
/// Informations requiered to make an assignation
/// </summary>
/// <param name="PlanId"> Plan's Id</param>
/// <param name="OperatorId"> Operator's Id</param>
public sealed record AssignationCreateDto(Guid PlanId, Guid OperatorId);

/// <summary>
/// Dto to obtain an assignation
/// </summary>
/// <param name="id"> Assignation's Id</param>
/// <param name="planId"> Plan's Id</param>
/// <param name="operatorId"> Operator's Id</param>
/// <param name="date"> Date of the assignations</param>
public sealed record AssignationDto(Guid id, Guid planId, Guid operatorId, DateOnly date);





//PlanAssigment-3

/// <summary>
/// Dto that storage information abaut the user
/// </summary>
/// <param name="isTech"> Boolean that say if user is a tech</param>
/// <param name="userId"> User's Id</param>
public sealed record AssigUserInfo(bool isTech, Guid userId);

/// <summary>
/// Obtain assignations of operators acording to filters parameters
/// </summary>
/// <param name="id"> Assignation's Id</param>
/// <param name="planId"> Plan's Id</param>
/// <param name="operatorId"> Operator's Id</param>
/// <param name="lineId"> Line's Id</param>
/// <param name="date"> Date of the assignations</param>
public sealed record AssignationFilterDto(Guid? id, Guid? planId, Guid? operatorId, Guid? lineId, DateOnly? date);