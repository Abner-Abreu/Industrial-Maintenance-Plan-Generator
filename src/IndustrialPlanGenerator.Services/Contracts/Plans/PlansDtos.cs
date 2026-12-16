using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
namespace IndustrialPlanGenerator.Services.Contracts.Plans;


// Created to operate by rols

/// <summary>
/// Send the information necessary to resolve is user is a Tech
/// </summary>
/// <param name="isTech"> Boolean that say if user is a tech</param>
/// <param name="techId"> Tech's id</param>
public sealed record PlanUserTechInfo(bool isTech, Guid techId);

/// <summary>
/// Send the information necessary to resolve is user is a Operator or a Tech in the ViewPlan endpoint
/// </summary>
/// <param name="isTech"> Boolean that say if user is a tech</param>
/// <param name="isOperator"> Boolean that say if user is a operator</param>
/// <param name="userId"> Tech's id</param>
public sealed record PlanViewUserInfo(bool isTech, bool isOperator, Guid userId);




// Plans-1

/// <summary>
/// Dto with parameters of a Maintenance Plan
/// </summary>
/// <param name="PreventiveProportion"> Data of Preventive Proportion</param>
/// <param name="CorrectiveProportion"> Data of Corrective Proportion</param>
/// <param name="PredictiveProportion"> Data of Predictive Proportion</param>
/// <param name="TotalTasks"> Total of tasks in the plan</param>
/// <param name="SystemCoverage"> Data of System Coverage</param>
/// <param name="MinCrit"> Minimal Criticality</param>
public sealed record PlanPrevParametersDto(double PreventiveProportion, double CorrectiveProportion, double PredictiveProportion, int TotalTasks, double SystemCoverage, Criticality MinCrit);

/// <summary>
/// Dto to obtain an information of a task
/// </summary>
/// <param name="id"> Task's Id</param>
/// <param name="description"> Task's Description</param>
/// <param name="type"> Task's Type</param>
/// <param name="criticality"> Task's Criticality</param>
/// <param name="systemId"> Task System's Id</param>
public sealed record PlanTaskDto(Guid id, string description, MaintenanceType type, Criticality criticality, Guid systemId);

/// <summary>
/// Tasks in order relationated to a plan
/// </summary>
/// <param name="order"> order number of the tasks</param>
/// <param name="task"> information of the task</param>
public sealed record PlanTasksinOrderDto(int order, PlanTaskDto task);

/// <summary>
/// Preview of a task and their parameters
/// </summary>
/// <param name="lineId"> Line's id</param>
/// <param name="parameters"> Plan's Parameters</param>
/// <param name="tasks"> Tasks that comform the plan</param>
/// <param name="strategy"> Strategy to be followed</param>
public sealed record PlanPrevDto(Guid lineId, PlanPrevParametersDto parameters, List<PlanTaskDto>? tasks, Strategy strategy);

/// <summary>
/// Get information results of a previsualization
/// </summary>
/// <param name="Tasks"> A list of Tasks</param>
/// <param name="criteria"> the results of the criteria compliments</param>
public sealed record GetPreviewInfo(List<PlanTasksinOrderDto> Tasks, CriteriaCheck criteria);





/// <summary>
/// Dto with the information of a Maintenance Plan
/// </summary>
/// <param name="id"> Plan's if</param>
/// <param name="lineId"> Line's id of the plan</param>
/// <param name="techId"> Tech's Id (creator of the plan)</param>
/// <param name="creationDate"> Date of Creation</param>
/// <param name="Status"> Status of the plan</param>
/// <param name="AllCriteriaMet"> Boolean with the criteria mets</param>
public sealed record PlanDto(Guid id, Guid lineId, Guid techId, DateOnly creationDate, PlanStatus Status, bool AllCriteriaMet, PlanParametersDto? PlanParameters = null, string? CreatorName = null);





// Plans-3

/// <summary>
/// Obtain Plans that complish with filter parameters
/// </summary>
/// <param name="LineId">Line's id (optional)</param>
/// <param name="Status"> Status of the Plan (Generated, Validated, Rejected) (optional)</param>
/// <param name="CreatorId"> Creator's id (optional)</param>
/// <param name="CreationDate"> Date of Creation (optional)</param>
public sealed record PlanFilterDto(Guid? LineId, PlanStatus? Status, Guid? CreatorId, DateOnly? CreationDate);





// Plans-4

/// <summary>
/// Dto with parameters of a Maintenance Plan
/// </summary>
/// <param name="PreventiveProportion"> Data of Preventive Proportion</param>
/// <param name="CorrectiveProportion"> Data of Corrective Proportion</param>
/// <param name="PredictiveProportion"> Data of Predictive Proportion</param>
/// <param name="TotalTasks"> Total of tasks in the plan</param>
/// <param name="SystemCoverage"> Data of System Coverage</param>
public sealed record PlanParametersDto(double PreventiveProportion, double CorrectiveProportion, double PredictiveProportion, int TotalTasks, double SystemCoverage);

/// <summary>
/// Information of a validation abaut a plan
/// </summary>
/// <param name="id"> Validation's id</param>
/// <param name="planManager"> information of a plan manager</param>
/// <param name="validacionDate"> date of validation</param>
/// <param name="comments"> Observations</param>
/// <param name="result"> validation result</param>
public sealed record PlanValidDto(Guid id, Guid planManagerId, DateOnly validacionDate, string comments, ValidationResult result);

/// <summary>
/// Dto to obtain a plan with parameters and validation
/// </summary>
/// <param name="Plan"> Maintenance Plan info</param>
/// <param name="Parameters"> Plan Parameters info (can be null cause the property parameters in Maintenance Plan)</param>
/// <param name="PlanTasks"> Plan's Tasks in order</param>
/// <param name="Validation"> Validation of a plan</param>
public sealed record PlanViewDto(PlanDto Plan, PlanParametersDto? Parameters, List<PlanTasksinOrderDto> PlanTasks, PlanValidDto? Validation);





// Plans-5

/// <summary>
/// Dto to save information abaut assignations
/// </summary>
/// <param name="id"> assignation id</param>
/// <param name="operatorId"> operator's Id</param>
public sealed record PlanAssigDto(Guid id, Guid operatorId);

/// <summary>
/// Information abaut the execution of a task
/// </summary>
/// <param name="id"> execution id</param>
/// <param name="task"> task information</param>
/// <param name="date"> execution's date</param>
/// <param name="compliance"> compliance boolean</param>
/// <param name="comments"> observations</param>
public sealed record PlanExecDto(Guid id, PlanTaskDto task, DateOnly date, bool compliance, string comments);

/// <summary>
/// Information abaut a reinspection
/// </summary>
/// <param name="id"> reinspection id</param>
/// <param name="execId"> execution id</param>
/// <param name="techId"> Reinspection support tech's Id</param>
/// <param name="Status"> reinspection status</param>
/// <param name="ManualResult"> reinspection manual result</param>
public sealed record PlanReinspDto(Guid id, Guid execId, Guid? techId, ReinspectionStatus Status, string? ManualResult);

/// <summary>
/// Dto that works as a History of an specific plan
/// </summary>
/// <param name="Validation"> Plan validation</param>
/// <param name="Operators"> Operators assigned to the plan</param>
/// <param name="Executions"> Plan executions</param>
/// <param name="Reinspections"> Reinspections request</param>
public sealed record PlanTrazabilityDto( PlanValidDto? Validation, List<PlanAssigDto> Assigments, List<PlanExecDto> Executions, List<PlanReinspDto> Reinspections);