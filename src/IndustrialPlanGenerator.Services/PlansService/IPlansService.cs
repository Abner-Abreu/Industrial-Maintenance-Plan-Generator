using System.Security.Claims;
using IndustrialPlanGenerator.Services.Contracts.Plans;

namespace IndustrialPlanGenerator.Services.Contracts.Plans;

public interface IPlansService
{
    /// <summary>
    /// Create a preview plan
    /// </summary>
    /// <param name="techInfo"> Information that say if user is a tech</param>
    /// <param name="planPrev"> Data abaut the new plan</param>
    /// <returns> Information abaut the previes of the plan, notAuth: if not authorize to create plans in this line, noTasks: no tasks in this line, badRequest: Parameter or total tasks are invalids</returns>
    Task<(GetPreviewInfo? info, bool notAuth, bool noTasks, bool badrequest)> PreviewPlan(PlanUserTechInfo techInfo, PlanPrevDto planPrev);

    /// <summary>
    /// Create a plan and if don't comply with the criterias is set as noncomplied
    /// </summary>
    /// <param name="techInfo"> Information that say if user is a tech</param>
    /// <param name="planPrev"> Data abaut the new plan</param>
    /// <returns> Information abaut the new plan created, notAuth: if not authorize to create plans in this line, noTasks: no tasks in this line, badRequest: Parameter or total tasks are invalids</returns>
    Task<(PlanDto? plan, bool notAuth, bool noTasks, bool badrequest)> CreatePlan(PlanUserTechInfo techInfo, PlanPrevDto planPrev);

    /// <summary>
    /// Obtain Maintenance Plans that complains with the filters params
    /// </summary>
    /// <param name="techInfo"> Information that say if user is a tech</param>
    /// <param name="filter"> filter parameters</param>
    /// <returns> Information abaut leaked plans, an Unauthorized boolean (if Tech want see a plan in a unauthorized line)</returns>
    Task<(List<PlanDto>? Plans, bool Unauthorized)> FilterPlans(PlanUserTechInfo techInfo, PlanFilterDto filter);

    /// <summary>
    /// Get the information abaut a Maintenance Plan
    /// </summary>
    /// <param name="id"> Plan's Id</param>
    /// <param name="userInfo"> Dates from the user to analize rol cases (Tech, Operator)</param>
    /// <returns> The information abaut the plan, boolean notFound (if there is not a plan with this id)</returns>
    Task<(PlanViewDto? result, bool notFound, bool Unauthorized)> ViewPlan(Guid id, PlanViewUserInfo userInfo);

    /// <summary>
    /// Get the history of a Maintenance Plan
    /// </summary>
    /// <param name="id"> Plan's Id</param>
    /// <returns> History of the plan, notFound boolean (if the plan wasn't found)</returns>
    Task<(PlanTrazabilityDto? result, bool notFound)> TrazabilityPlan(Guid id);

}