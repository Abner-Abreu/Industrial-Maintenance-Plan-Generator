using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Services.Contracts.Validations;

public class PlanValidationServicesStub : IPlanValidationService
{
    IMaintenancePlanRepository planRepository;
    ITechnicianRepository technicianRepository;
    IPlantManagerRepository plantManagerRepository;

    public PlanValidationServicesStub(IMaintenancePlanRepository planRepository, ITechnicianRepository technicianRepository, IPlantManagerRepository plantManagerRepository)
    {
        this.planRepository = planRepository;
        this.technicianRepository = technicianRepository;
        this.plantManagerRepository = plantManagerRepository;
    }

    public async Task<(ValidationDto? result, bool validateSelf, bool noGeneratePlan, bool NonCriteria, bool NonValidwithoutComments, bool NotFound, bool notValidPermiss)> ValidatePlan(Guid planId, ValidUserTechinfo userInfo, ValidCreateDto validationInfo)
    {
        MaintenancePlan? plan = await planRepository.GetByIdAsync(planId);

        if(plan == null)
        {
            return (null, false, false, false, false, true, false);
        }

        if (userInfo.isTech && ! await technicianRepository.IsAuthorizedInLineAsync(userInfo.techId, plan.LineId, TechnicianPermission.Validate))
        {
            return (null, false, false, false, false, false, true);
        }

        if(userInfo.isTech && userInfo.techId == plan.TechnicianCreatorId)
        {
            return (null, true, false, false, false, false, false);
        }

        if(plan.Status != PlanStatus.Generated)
        {
            return (null, false, true, false, false, false, false);
        }

        if(!plan.AllCriteriaMet && validationInfo.Result == ValidationResult.Approved)
        {
            return (null, false, false, true, false, false, false);
        }

        if(validationInfo.Result == ValidationResult.Rejected && string.IsNullOrEmpty(validationInfo.Comments))
        {
            return (null, false, false, false, true, false, false);
        }

        PlanValidation validation = new PlanValidation
        {
            Id =  Guid.CreateVersion7(),
            MaintenancePlanId = planId,
            PlantManagerId = userInfo.techId,
            ValidationDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Observations = string.IsNullOrEmpty(validationInfo.Comments) ? string.Empty : validationInfo.Comments,
            Result = validationInfo.Result,
            NewPlanRequired = validationInfo.NewPlanRequest,
            MaintenancePlan = plan,
            PlantManager = (await plantManagerRepository.GetByIdAsync(userInfo.techId))!,
        };

        plan.PlanValidations.Add(validation);
        planRepository.Update(plan);

        ValidationDto result = new ValidationDto(validation.Id,validation.MaintenancePlanId, validation.PlantManagerId, validation.ValidationDate, validation.Observations, validation.Result);

        return (result, false, false, false, false, false, false);
    }

    public async Task<List<ValidationDto>> GetValidations(ValidUserTechinfo userInfo, ValidFilterDto filter)
    {
        List<MaintenancePlan> plans = (await planRepository.FindAsync(null, null, null, null)).ToList();
        List<ValidationDto> validations = new List<ValidationDto>();
        Technician? tech = await technicianRepository.GetByIdAsync(userInfo.techId);

        foreach (MaintenancePlan plan in plans)
        {
            if (userInfo.isTech && tech != null && !tech.Lines.Select(l => l.LineId).Contains(plan.LineId)) { continue; }

            validations.Concat(plan.PlanValidations.Select(pv => new ValidationDto(pv.Id, pv.MaintenancePlanId, pv.PlantManagerId, pv.ValidationDate, pv.Observations, pv.Result)));
        }
    
        var result = validations.AsQueryable();

        if (filter.ReviewerId.HasValue)
        {
            result.Where(c => c.planManagerId == filter.ReviewerId);
        }

        if (filter.Result.HasValue)
        {
            result.Where(c => c.result == filter.Result);
        }

        if (filter.Date.HasValue)
        {
            result.Where(c => c.validationDate == filter.Date);
        }

        return result.ToList();

    }
}