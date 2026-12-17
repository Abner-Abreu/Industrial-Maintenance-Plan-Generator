using System.Security.Claims;
using IndustrialPlanGenerator.Services.Contracts.Validations;

public interface IPlanValidationService
{
    /// <summary>
    /// Create a Validation
    /// </summary>
    /// <param name="planId"> Plan's id</param>
    /// <param name="userInfo"> Dates of user</param>
    /// <param name="validationInfo"> Information abaut the validation</param>
    /// <returns>return info of the validation, bool validateSelf: if user validate his plan, bool noGeneratePlan: is a non generate plan, bool NonCriteria: plan does not comply with criterias, bool NonValidwithoutComments: Not validate the plan without Observations, bool NotFound: if there is not a plan with this id, bool notValidPermiss: if dont have permission to validate plans in this line</returns>
    Task<(ValidationDto? result, bool validateSelf, bool noGeneratePlan, bool NonCriteria, bool NonValidwithoutComments, bool NotFound, bool notValidPermiss)> ValidatePlan(Guid planId, ValidUserTechinfo userInfo, ValidCreateDto validationInfo);

    /// <summary>
    /// Get filtered validations
    /// </summary>
    /// <param name="filter"> filter's parameters</param>
    /// <returns> List with the informations of validations that comply with filters</returns>
    Task<List<ValidationDto>> GetValidations(ValidUserTechinfo userInfo, ValidFilterDto filter);

}