using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;
namespace IndustrialPlanGenerator.Services.Contracts.Reports;

public interface IReportService
{
    /// <summary>
    /// Report withplans and parameters in a line
    /// </summary>
    /// <param name="lineId"> line id (optional)</param>
    /// <param name="user"> user Info </param>
    /// <returns> a list of Maintenance Plan and his parameters, techNoAuth (tech was not auth in this line)</returns>
    Task<(List<ReportPlanParametersDto> report, bool techNoAuth)> GetGeneratedPlans(Guid lineId, ReportUserInfoDto user);

    
    /// <summary>
    /// Information of More executed tasks in this line
    /// </summary>
    /// <param name="lineId"> line Id (optional)</param>
    /// <param name="user"> user Info</param>
    /// <returns> More executed tasks, techNoAuth (tech was not auth in this line)</returns>
    Task<(List<ReportTasksDto> report, bool techNoAuth)> GetMoreExecTasks(Guid lineId, int top, ReportUserInfoDto user);


    /// <summary>
    /// Get validated plans by Plan Manager Id
    /// </summary>
    /// <param name="reviewerid"> plan manager id</param>
    /// <param name="user"> user Info</param>
    /// <returns> A list of validates plans</returns>
    Task<List<ReportPlanValidationDto>> GetValidPlans(Guid reviewerid, ReportUserInfoDto user);


    /// <summary>
    /// Get performance of employees in a plan
    /// </summary>
    /// <param name="planId"> plan id</param>
    /// <param name="user"> user Info</param>
    /// <returns> Performance Report,    ............................  </returns>
    Task<(List<ReportOperatorPerformanceDto> report, bool techNoAuth)> GetPerformance(Guid planId, ReportUserInfoDto user);


    /// <summary>
    /// Compare plans in diferents lines
    /// </summary>
    /// <param name="lineIds"> line Ids to compare</param>
    /// <param name="user"> user Info</param>
    /// <returns> Report that compare plans in diferent line, lineNotFound: (line was not found), techNoAuth (tech was not auth in this line)</returns>
    Task<(List<ReportComparativaPlanDto> report, bool techNoAuth)> GetPlansinLines(List<Guid>lineIds, ReportUserInfoDto user);


    /// <summary>
    /// Get correlation between average performance of employees and criticality
    /// </summary>
    /// <param name="lineId"> line id</param>
    /// <param name="user"> user Info </param>
    /// <returns> Correlation Report, lineNotFound: (line was not found), techNoAuth (tech was not auth in this line)</returns>
    Task<(List<ReportLineAvgPerfDto> report, bool techNoAuth )> GetCorrelation(Guid lineId, ReportUserInfoDto user);


    /// <summary>
    /// Get tasks with more incompliance rate
    /// </summary>
    /// <param name="lineId"> line id</param>
    /// <param name="user"> user Info</param>
    /// <returns> More incompliance tasks, lineNotFound: (line was not found), techNoAuth (tech was not auth in this line)</returns>
    Task<(List<ReportNonComplianceTasksDto> report, bool techNoAuth )> GetNonComplianceTasks(Guid lineId, ReportUserInfoDto user);

    /// <summary>
    /// Reinspection vs Operator in a turn
    /// </summary>
    /// <param name="lineId"> line id</param>
    /// <param name="user"> user Info</param>
    /// <returns>Report of comparative, lineNotFound: (line was not found), techNoAuth (tech was not auth in this line)</returns>
    Task<(List<ReportReinspection> report, bool techNoAuth )> GetReinspVsTurn(Guid lineId, ReportUserInfoDto user);


}