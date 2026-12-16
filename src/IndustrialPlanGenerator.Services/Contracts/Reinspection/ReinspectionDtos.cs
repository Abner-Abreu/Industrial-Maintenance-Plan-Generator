using IndustrialPlanGenerator.Domain.Enums;
namespace IndustrialPlanGenerator.Services.Contracts.Reinspection;


// Reinspection-1

/// <summary>
/// Saves dates of an execution
/// </summary>
/// <param name="executionId"> execution's Id</param>
/// <param name="taskId"> task's Id</param>
/// <param name="comments"> Observations</param>
public sealed record ReinspectionExecDto(Guid executionId, Guid taskId, string comments);

/// <summary>
/// Creacion de Reinspecciones
/// </summary>
/// <param name="execution"> Datesof an execution to make the reinspection</param>
/// <param name="techId"> Reinspection Tech's support (optional)</param>
public sealed record ReinspectionCreateDto(ReinspectionExecDto execution, Guid? techId);

/// <summary>
/// Get dates of the reinspection
/// </summary>
/// <param name="id"> Reinspection's Id</param>
/// <param name="exec"> Reinspection's dates</param>
/// <param name="techId"> Reinspection tech support's Id (can be null)</param>
/// <param name="date"> Date of creation</param>
/// <param name="status"> Reinspection's status</param>
/// <param name="manualResult"> Manual result of the reinspection</param>
public sealed record ReinspectionDto(Guid id, ReinspectionExecDto exec, Guid? techId, DateOnly date, ReinspectionStatus status, string? manualResult, DateOnly? resultDate = null);





// Reinspection-2

/// <summary>
/// Save the user info
/// </summary>
/// <param name="isTech"> If user is a tech is True</param>
/// <param name="isOperator"> If user is an operator is True</param></param>
/// <param name="userId"> user Id</param>
public sealed record ReinspectionUserInfo(bool isTech, bool isOperator, Guid userId);

/// <summary>
/// Filter to reinspections
/// </summary>
/// <param name="Status"> Reinspection's status (Pending, InProgress, Completed)</param>
/// <param name="LineId"> Line's id</param>
/// <param name="OperatorId"> Operator's id</param>
/// <param name="TechId"> tech support id</param>
public sealed record ReinspectionFilterDto(ReinspectionStatus? Status, Guid? LineId, Guid? OperatorId, Guid? TechId);





// Reinspection-4

/// <summary>
/// Result of a Reinspection
/// </summary>
/// <param name="ManualResult"> Information of the result</param>
public sealed record ReinspectionResultDto(string? ManualResult);