using System.Security.Claims;
using IndustrialPlanGenerator.Services.Contracts.PlanAssig;

public interface IAssigPlans
{
    /// <summary>
    /// Make an assignation
    /// </summary>
    /// <param name="assig"> Dates of assignations</param>
    /// <returns> Values of the assignation, bool isNotValid (is plan is not valid), bool belongline (if operator don't belog in that line), bool IsDouble (if is a double assignation), bool NotFound (if plan or operator wasn't found)</returns>
    Task<(AssignationDto? assignation, bool isNotValid, bool notBelongLine, bool IsDouble, bool NotFound)> CreateAssig(AssignationCreateDto assig);


    /// <summary>
    /// Cancel an assignation
    /// </summary>
    /// <param name="id"> asignation's Id</param>
    /// <returns> Boolean that says if operation was sucessful</returns>
    Task<bool> CancelAssig(Guid id);


    /// <summary>
    /// Get a list of assignation with filter parameters
    /// </summary>
    /// <param name="user"> User information</param>
    /// <param name="filter"> Filter parameters</param>
    /// <returns> A list of assignations that comply with filter parameters, unauthorized (if tech select an unauthorized line)</returns>
    Task<(List<AssignationDto>, bool unauthorized)> GetAssig(AssigUserInfo user, AssignationFilterDto filter);
}