using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Services.Contracts.Validations;
using IndustrialPlanGenerator.Domain.Persistence;

namespace IndustrialPlanGenerator.Services.PlanValidations;

/// <inheritdoc cref="IPlanValidationService"/>
public sealed class PlanValidationService(
    IUnitOfWork uow) : IPlanValidationService
{
    public async Task<(ValidationDto? result, bool validateSelf, bool noGeneratePlan, bool NonCriteria, bool NonValidwithoutComments, bool NotFound, bool notValidPermiss)> ValidatePlan(Guid planId, ValidUserTechinfo userInfo, ValidCreateDto validationInfo)
    {
        var plan = await uow.Plans.GetByIdAsync(planId);
        if (plan == null)
        {
            return (null, false, false, false, false, true, false);
        }

        if (userInfo.isTech && !await uow.Technicians.IsAuthorizedInLineAsync(userInfo.techId, plan.LineId, TechnicianPermission.Validate))
        {
            return (null, false, false, false, false, false, true);
        }

        if (userInfo.isTech && userInfo.techId == plan.TechnicianCreatorId)
        {
            return (null, true, false, false, false, false, false);
        }

        if (plan.Status != PlanStatus.Generated)
        {
            return (null, false, true, false, false, false, false);
        }

        if (!plan.AllCriteriaMet && validationInfo.Result == ValidationResult.Approved)
        {
            return (null, false, false, true, false, false, false);
        }

        if (validationInfo.Result == ValidationResult.Rejected && string.IsNullOrEmpty(validationInfo.Comments))
        {
            return (null, false, false, false, true, false, false);
        }

        var plantManager = await uow.PlantManagers.GetByIdAsync(userInfo.techId);
        if (plantManager == null)
        {
            return (null, false, false, false, false, false, true);
        }

        // Keep the Id empty so EF Core generates it on insert. Assigning a non-empty Guid
        // here would make EF treat this new validation as an existing row and issue an UPDATE.
        var validation = new PlanValidation
        {
            Id = Guid.Empty,
            MaintenancePlanId = planId,
            PlantManagerId = userInfo.techId,
            ValidationDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Observations = string.IsNullOrEmpty(validationInfo.Comments) ? string.Empty : validationInfo.Comments,
            Result = validationInfo.Result,
            NewPlanRequired = validationInfo.NewPlanRequest
        };

        // Keep the plan status in sync with the validation result. The plan is already
        // tracked by EF Core, so assigning Status is enough to persist the update.
        plan.Status = validationInfo.Result == ValidationResult.Approved
            ? PlanStatus.Validated
            : PlanStatus.Rejected;

        plan.PlanValidations.Add(validation);
        await uow.SaveChangesAsync();

        var result = new ValidationDto(validation.Id, validation.MaintenancePlanId, validation.PlantManagerId, validation.ValidationDate, validation.Observations, validation.Result);
        return (result, false, false, false, false, false, false);
    }

    public async Task<List<ValidationDto>> GetValidations(ValidUserTechinfo userInfo, ValidFilterDto filter)
    {
        var plans = (await uow.Plans.FindAsync(null, null, null, null)).ToList();
        var validations = new List<ValidationDto>();
        var technician = await uow.Technicians.GetWithLineAsync(userInfo.techId);
 

        foreach (var plan in plans)
        {
            if (userInfo.isTech && technician != null && !technician.Lines.Select(l => l.LineId).Contains(plan.LineId)) 
            { 
                continue; 
            }

            var planValidations = plan.PlanValidations.Select(pv => new ValidationDto(pv.Id, pv.MaintenancePlanId, pv.PlantManagerId, pv.ValidationDate, pv.Observations, pv.Result)).ToList();
            validations.AddRange(planValidations);
        }

        var result = validations.AsQueryable();

        if (filter.ReviewerId.HasValue)
        {
            result = result.Where(c => c.planManagerId == filter.ReviewerId.Value);
        }

        if (filter.Result.HasValue)
        {
            result = result.Where(c => c.result == filter.Result.Value);
        }

        if (filter.Date.HasValue)
        {
            result = result.Where(c => c.validationDate == filter.Date.Value);
        }

        return result.ToList();
    }
}