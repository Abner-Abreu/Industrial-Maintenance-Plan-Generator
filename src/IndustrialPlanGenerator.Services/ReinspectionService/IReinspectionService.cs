using System.Security.Claims;
using IndustrialPlanGenerator.Services.Contracts.Reinspection;

public interface IReinspectionService
{
    /// <summary>
    /// Make a Reinspection
    /// </summary>
    /// <param name="data"> Data of the reinspection</param>
    /// <returns> Get the reinspection, MyExec: (if execution dont belong to the user), TechAuthorize: (if user dont have permission)</returns>
    Task<(ReinspectionDto? reinspection, bool notBelongExec, bool TechUnauthorize, bool NotFound)> GenerateReinspection(ReinspectionCreateDto data);


    /// <summary>
    /// Get a list of reinspection by filter
    /// </summary>
    /// <param name="filter"> filter parameters</param>
    /// <returns> Get the list of reinspection Leakeds</returns>
    Task<List<ReinspectionDto>> GetReinspections(ReinspectionFilterDto filter);


    /// <summary>
    /// Get Reinspection by Id
    /// </summary>
    /// <param name="id"> Reinspection's Id</param>
    /// <returns> Dates of the reinspection, notFound (if there is not a reinspection with this is)</returns>
    Task<(ReinspectionDto? reinspection, bool notFound, bool Unauthorized)> GetReinspectionsbyId(Guid id);


    /// <summary>
    /// Insert a result of the reinspection in the reinspection request
    /// </summary>
    /// <param name="id"> reinspection's id</param>
    /// <param name="result"> Reinspection result</param>
    /// <returns> Booleans that says if reinspection wasn't found, user was not authorized or reinspection status is not processable</returns>
    Task<(bool notFound, bool Unauthorized, bool unprocessableEntity)> PutReinspectionResult(Guid id, ReinspectionResultDto result);

    /// <summary>
    /// Update the reinspection status
    /// </summary>
    /// <param name="id"> reinspection id</param>
    /// <returns> Booleans that says if reinspection wasn't found, user was not authorized or reinspection status is not processable</returns>
    Task<(bool notFound, bool Unauthorized, bool unprocessableEntity)> PutReinspectionStatus(Guid id);

}