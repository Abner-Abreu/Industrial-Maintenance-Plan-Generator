using System.Data.Common;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
namespace IndustrialPlanGenerator.Services.Contracts.Reports;


// Endpont Report-1

/// <summary>
/// Saves the user information
/// </summary>
/// <param name="isTech"> says if user is a tech</param>
/// <param name="userId"> user Id</param>
public sealed record ReportUserInfoDto(bool isTech, Guid userId);

/// <summary>
/// Information of the plan report
/// </summary>
/// <param name="planId"> Plan Id</param>
/// <param name="creatorId"> Plan creator id</param>
/// <param name="creationDate"> Creation Date</param>
public sealed record ReportPlanDto(Guid planId, Guid creatorId, DateOnly creationDate);

/// <summary>
/// Save the parameters of a plan
/// </summary>
/// <param name="preventiveProportion"> PreventiveProportion Parameter</param>
/// <param name="correctiveProportion"> CorrectiveProportion Parameter</param>
/// <param name="predictiveProportion"> PredictiveProportion Parameter</param>
public sealed record ReportParametersDto(double preventiveProportion, double correctiveProportion, double predictiveProportion);

/// <summary>
/// Get a Maintenance Plan and its parameters
/// </summary>
/// <param name="Plan"> Maintenance Plan</param>
/// <param name="Parameter"> Plan parameters</param>
public sealed record ReportPlanParametersDto( ReportPlanDto Plan, ReportParametersDto Parameter);





// Endpont Report-2

/// <summary>
/// Get task information
/// </summary>
/// <param name="id"> task id</param>
/// <param name="description"> description</param>
/// <param name="criticality"> criticality</param>
/// <param name="systemId"> task system id</param>
public sealed record ReportTasksDto(Guid id, string description, Criticality criticality, Guid systemId);





// Endpont Report-3

/// <summary>
/// Save information of validations
/// </summary>
/// <param name="validationId"> validation id</param>
/// <param name="result"> result of the validation</param>
/// <param name="date"> date of the validation</param>
/// <param name="comments"> observations</param>
public sealed record ReportValidationDto(Guid validationId, ValidationResult result, DateOnly date, string comments);

/// <summary>
/// Get maintenance plans and his validations
/// </summary>
/// <param name="Plan"> validate Plan</param>
/// <param name="Validation"> Validation</param>
public sealed record ReportPlanValidationDto(ReportPlanDto Plan, ReportValidationDto Validation);





// Endpont Report-4

/// <summary>
/// Get performance of a operator in a plan
/// </summary>
/// <param name="taskId"> Task id</param>
/// <param name="criticality"> criticality</param>
/// <param name="compliance"> compliment of task</param>
public sealed record ReportPerformanceDto(Guid taskId, Criticality criticality, bool compliance);

/// <summary>
/// Performance of Operators in a plan
/// </summary>
/// <param name="operatorId"> Operador Id</param>
/// <param name="performance"> Dates of the performance</param>
public sealed record ReportOperatorPerformanceDto(Guid operatorId, List<ReportPerformanceDto> performance);





// Endpont Report-5

/// <summary>
/// System distribution of a task
/// </summary>
/// <param name="systemId"> system id</param>
/// <param name="systemName"> name of the system</param>
/// <param name="criticality"> criticality of the task</param>
public sealed record ReportDistribDto(Guid systemId, string systemName, Criticality criticality);

/// <summary>
/// Comparative of a maintenance plan
/// </summary>
/// <param name="distribution"> system distribution and criterias</param>
/// <param name="criteriaMet"> criterias mets</param>
public sealed record ReportPlanCompDto(List<ReportDistribDto> distribution, bool criteriaMet);

/// <summary>
/// Comparative of plans that belong in a line
/// </summary>
/// <param name="LineasId"> Line id</param>
/// <param name="Planes"> List of result od Maintenance plans (wich one with his criterias and distributions)</param>
public sealed record ReportComparativaPlanDto(Guid lineId, List<ReportPlanCompDto> comparativeValues);





// Endpont Report-6

/// <summary>
/// Get the performance of a task in a plan
/// </summary>
/// <param name="task"> Task dates</param>
/// <param name="compliance"> compliance value</param>
/// <param name="comments"> Observations</param>
public sealed record ReportAveragePerformanceDto(ReportTasksDto task, bool compliance, string comments);

/// <summary>
/// Get correlation of performance and criticality
/// </summary>
/// <param name="criticality"> objetive criticality</param>
/// <param name="Performance"> List of performance of a tasks</param>
public sealed record ReportLineAvgPerfDto(Criticality criticality, List<ReportAveragePerformanceDto> Performance);





// Endpont Report-7

/// <summary>
/// Save tasks with more uncompliance rate
/// </summary>
///<param name="lineId"> line id</param>
/// <param name="task"> task information</param>
/// <param name="techId"> tech id</param>
public sealed record ReportNonComplianceTasksDto(Guid lineId, ReportTasksDto task, Guid techId);





// Endpont Report-8

/// <summary>
/// Get comparative between operator that make a reinspection request and operator that dont in the same turn
/// </summary>
/// <param name="reinspectionOperators"> Operators that make reinspections</param>
/// <param name="otherOperators"> operators that dont</param>
/// <param name="percentage"> percentage</param>
public sealed record ReinspectionVsTurnDto(List<Guid> reinspectionOperators, List<Guid> otherOperators, double percentage);

/// <summary>
/// Comparative per turn
/// </summary>
/// <param name="shiftId"> shift id</param>
/// <param name="comparative"> comparative values</param>
public sealed record ReportReinspection(Guid shiftId, ReinspectionVsTurnDto comparative);