using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Persistence;

namespace IndustrialPlanGenerator.Services.Plans;

/// <inheritdoc cref="IPlansService"/>
public sealed class PlansService(
    IUnitOfWork uow,
    SelectFactory factory) : IPlansService
{
    public async Task<(GetPreviewInfo? info, bool notAuth, bool noTasks, bool badrequest)> PreviewPlan(PlanUserTechInfo techInfo, PlanPrevDto planPrev)
    {
        if (techInfo.isTech && !await uow.Technicians.IsAuthorizedInLineAsync(techInfo.techId, planPrev.lineId, TechnicianPermission.Generate))
        {
            return (null, true, false, false);
        }

        if (!IsValidParameters(planPrev.parameters))
        {
            return (null, false, false, true);
        }

        var candidates = (await uow.Tasks.FindAsync(null, planPrev.lineId, null, null)).ToList();

        if (candidates.Count == 0)
        {
            return (null, false, true, false);
        }

        var selectedTasks = new List<MaintenanceTask>();
        if (planPrev.tasks?.Count > 0)
        {
            var allTasks = (await uow.Tasks.FindAsync(null, null, null, null)).ToList();
            selectedTasks = allTasks.Where(t => planPrev.tasks.Any(pt => pt.id == t.Id)).ToList();
        }

        var selectionMethod = factory.MakeFactory(planPrev.strategy);
        var sortedTasks = selectionMethod.SelectTasks(candidates, selectedTasks, planPrev.parameters);

        // Get total systems in the line for coverage calculation
        var systemsInLine = await uow.Equipments.GetByLineaAsync(planPrev.lineId);
        var totalSystemsInLine = systemsInLine.Count;

        var criterias = new CriteriaCheck();
        criterias.Analize(sortedTasks, planPrev.parameters, totalSystemsInLine);

        var results = sortedTasks.Select((task, index) => new PlanTasksinOrderDto(
            index + 1,
            new PlanTaskDto(task.Id, task.Description, task.Type, task.Criticality, task.SystemId)
        )).ToList();

        return (new GetPreviewInfo(results, criterias), false, false, false);
    }

    public async Task<(PlanDto? plan, bool notAuth, bool noTasks, bool badrequest)> CreatePlan(PlanUserTechInfo techInfo, PlanPrevDto planPrev)
    {
        var userTech = await uow.Technicians.GetWithLineAsync(techInfo.techId);
        if (userTech == null)
        {
            return (null, true, false, false);
        }

        if (techInfo.isTech && !await uow.Technicians.IsAuthorizedInLineAsync(techInfo.techId, planPrev.lineId, TechnicianPermission.Generate))
        {
            return (null, true, false, false);
        }

        if (!IsValidParameters(planPrev.parameters))
        {
            return (null, false, false, true);
        }

        var candidates = (await uow.Tasks.FindAsync(null, planPrev.lineId, null, null)).ToList();

        if (candidates.Count == 0)
        {
            return (null, false, true, false);
        }

        var selectedTasks = new List<MaintenanceTask>();
        if (planPrev.tasks?.Count > 0)
        {
            var allTasks = (await uow.Tasks.FindAsync(null, null, null, null)).ToList();
            selectedTasks = allTasks.Where(t => planPrev.tasks.Any(pt => pt.id == t.Id)).ToList();
        }

        var selectionMethod = factory.MakeFactory(planPrev.strategy);
        var sortedTasks = selectionMethod.SelectTasks(candidates, selectedTasks, planPrev.parameters);

        // Get total systems in the line for coverage calculation
        var systemsInLine = await uow.Equipments.GetByLineaAsync(planPrev.lineId);
        var totalSystemsInLine = systemsInLine.Count;

        var criterias = new CriteriaCheck();
        criterias.Analize(sortedTasks, planPrev.parameters, totalSystemsInLine);

        var newPlanId = Guid.CreateVersion7();
        var now = DateOnly.FromDateTime(DateTime.UtcNow);

        var newPlan = new MaintenancePlan
        {
            Id = newPlanId,
            LineId = planPrev.lineId,
            TechnicianCreatorId = techInfo.techId,
            CreationDate = now,
            Status = PlanStatus.Generated,
            AllCriteriaMet = !criterias.insuficientTasks && criterias.minCriticality && criterias.minSysCoverage,
            PlanParameters = new PlanParameters
            {
                Id = Guid.CreateVersion7(),
                PlanId = newPlanId,
                PreventiveProportion = (double)criterias.typeCounter[MaintenanceType.Preventive] / criterias.totalTasks,
                CorrectiveProportion = (double)criterias.typeCounter[MaintenanceType.Corrective] / criterias.totalTasks,
                PredictiveProportion = (double)criterias.typeCounter[MaintenanceType.Predictive] / criterias.totalTasks,
                TotalTasks = criterias.totalTasks,
                SystemCoverage = criterias.systemCoverage
            },
            PlanTasks = new List<PlanTask>(),
            PlanValidations = new List<PlanValidation>(),
            PlanAssignments = new List<PlanAssignment>()
        };

        var counter = 1;
        foreach (var task in sortedTasks)
        {
            newPlan.PlanTasks.Add(new PlanTask
            {
                PlanId = newPlan.Id,
                TaskId = task.Id,
                Order = counter++
            });
        }

        await uow.Plans.AddAsync(newPlan);
        await uow.SaveChangesAsync();

        var result = new PlanDto(newPlan.Id, newPlan.LineId, userTech.Id, newPlan.CreationDate, newPlan.Status, newPlan.AllCriteriaMet);
        return (result, false, false, false);
    }

    public async Task<(List<PlanDto>? Plans, bool Unauthorized)> FilterPlans(PlanUserTechInfo techInfo, PlanFilterDto filter)
    {
        var techLineIds = new List<Guid>();
        if (techInfo.isTech)
        {
            var userTech = await uow.Technicians.GetWithLineAsync(techInfo.techId);
            if (userTech == null) return (new List<PlanDto>(), true);
            techLineIds = userTech.Lines.Select(l => l.LineId).ToList();
        }

        if (filter.LineId == null && techInfo.isTech)
        {
            var filteredPlans = new List<MaintenancePlan>();
            foreach (var lineId in techLineIds)
            {
                var plansByLine = await uow.Plans.GetByLineAsync(lineId);
                var filtered = plansByLine.Where(p => p.Status == filter.Status && p.TechnicianCreatorId == filter.CreatorId && p.CreationDate == filter.CreationDate).ToList();
                filteredPlans.AddRange(filtered);
            }

            return (filteredPlans.Select(p => new PlanDto(p.Id, p.LineId, p.TechnicianCreatorId, p.CreationDate, p.Status, p.AllCriteriaMet, GetPlanParametersDto(p.PlanParameters), GetCreatorName(p.Technician))).ToList(), false);
        }
        else if (filter.LineId == null && !techInfo.isTech)
        {
            var filteredPlans = await uow.Plans.FindAsync(null, filter.Status, filter.CreatorId, filter.CreationDate);
            return (filteredPlans.Select(p => new PlanDto(p.Id, p.LineId, p.TechnicianCreatorId, p.CreationDate, p.Status, p.AllCriteriaMet, GetPlanParametersDto(p.PlanParameters), GetCreatorName(p.Technician))).ToList(), false);
        }
        else if (techInfo.isTech && filter.LineId != null && !techLineIds.Contains(filter.LineId.Value))
        {
            return (new List<PlanDto>(), true);
        }
        else
        {
            var filteredPlans = await uow.Plans.FindAsync(filter.LineId, filter.Status, filter.CreatorId, filter.CreationDate);
            return (filteredPlans.Select(p => new PlanDto(p.Id, p.LineId, p.TechnicianCreatorId, p.CreationDate, p.Status, p.AllCriteriaMet, GetPlanParametersDto(p.PlanParameters), GetCreatorName(p.Technician))).ToList(), false);
        }
    }

    private PlanParametersDto? GetPlanParametersDto(PlanParameters? planParameters)
    {
        if (planParameters == null) return null;

        return new PlanParametersDto(
            PreventiveProportion: planParameters.PreventiveProportion,
            PredictiveProportion: planParameters.PredictiveProportion,
            CorrectiveProportion: planParameters.CorrectiveProportion,
            TotalTasks: planParameters.TotalTasks,
            SystemCoverage: planParameters.SystemCoverage
        );
    }
    private string? GetCreatorName(Technician? technician)
    {
        if (technician == null) return null;

        User? creator = uow.Users.GetByIdAsync(technician.Id).Result;

        if (creator == null) return null;
        
        return creator.Name;
    }

    public async Task<(PlanViewDto? result, bool notFound, bool Unauthorized)> ViewPlan(Guid id, PlanViewUserInfo userInfo)
    {
        var plan = await uow.Plans.GetByIdAsync(id);
        if (plan == null) return (null, true, false);

        if (userInfo.isTech)
        {
            var userTech = await uow.Technicians.GetWithLineAsync(userInfo.userId);
            var techLines = userTech?.Lines.Select(l => l.LineId).ToList() ?? [];
            if (!techLines.Contains(plan.LineId)) return (null, false, true);
        }

        if (userInfo.isOperator)
        {
            var operatorAssignments = await uow.PlanAssignments.GetByOperatorAsync(userInfo.userId);
            var assigs = operatorAssignments.Select(a => a.PlanId).ToList();
            if (!assigs.Contains(plan.Id)) return (null, false, true);
        }

        var parameters = plan.PlanParameters;
        PlanParametersDto? parametersDto = null;
        if (parameters != null)
        {
            parametersDto = new PlanParametersDto(parameters.PreventiveProportion, parameters.CorrectiveProportion, parameters.PredictiveProportion, parameters.TotalTasks, parameters.SystemCoverage);
        }

        var tasks = plan.PlanTasks.Select(pt => new PlanTasksinOrderDto(
            pt.Order,
            new PlanTaskDto(
                pt.MaintenanceTask.Id,
                pt.MaintenanceTask.Description,
                pt.MaintenanceTask.Type,
                pt.MaintenanceTask.Criticality,
                pt.MaintenanceTask.SystemId
            ))).ToList();

        var validation = plan.PlanValidations.OrderByDescending(pv => pv.ValidationDate).FirstOrDefault();
        PlanValidDto? validationDto = null;
        if (validation != null)
        {
            validationDto = new PlanValidDto(validation.Id, validation.PlantManagerId, validation.ValidationDate, validation.Observations, validation.Result);
        }

        var newView = new PlanViewDto(
            new PlanDto(plan.Id, plan.LineId, plan.TechnicianCreatorId, plan.CreationDate, plan.Status, plan.AllCriteriaMet),
            parametersDto,
            tasks,
            validationDto
        );

        return (newView, false, false);
    }

    public async Task<(PlanTrazabilityDto? result, bool notFound)> TrazabilityPlan(Guid id)
    {
        var plan = await uow.Plans.GetByIdAsync(id);
        if (plan == null) return (null, true);

        var validation = plan.PlanValidations.OrderByDescending(pv => pv.ValidationDate).FirstOrDefault();
        PlanValidDto? validationDto = null;
        if (validation != null)
        {
            validationDto = new PlanValidDto(validation.Id, validation.PlantManagerId, validation.ValidationDate, validation.Observations, validation.Result);
        }

        var planAssigs = new List<PlanAssigDto>();
        var planExecs = new List<PlanExecDto>();
        var reinspDtos = new List<PlanReinspDto>();

        foreach (var assig in plan.PlanAssignments)
        {
            planAssigs.Add(new PlanAssigDto(assig.Id, assig.OperatorId));

            foreach (var te in assig.TaskExecutions)
            {
                planExecs.Add(new PlanExecDto(
                    te.Id,
                    new PlanTaskDto(te.MaintenanceTask.Id, te.MaintenanceTask.Description, te.MaintenanceTask.Type, te.MaintenanceTask.Criticality, te.MaintenanceTask.SystemId),
                    te.Date,
                    te.Completed,
                    te.Observations
                ));

                foreach (var r in te.ReinspectionRequests)
                {
                    reinspDtos.Add(new PlanReinspDto(r.Id, r.ExecutionId, r.SupportTechnicianId, r.Status, r.ManualResult));
                }
            }
        }

        var trazability = new PlanTrazabilityDto(
            validationDto,
            planAssigs,
            planExecs,
            reinspDtos
        );
        return (trazability, false);
    }

    private static bool IsValidParameters(PlanPrevParametersDto parameters)
    {
        if (parameters.TotalTasks <= 0) return false;
        if (parameters.PreventiveProportion < 0 || parameters.PreventiveProportion > 1) return false;
        if (parameters.CorrectiveProportion < 0 || parameters.CorrectiveProportion > 1) return false;
        if (parameters.PredictiveProportion < 0 || parameters.PredictiveProportion > 1) return false;
        if (parameters.SystemCoverage < 0 || parameters.SystemCoverage > 1) return false;

        var sum = parameters.PreventiveProportion + parameters.CorrectiveProportion + parameters.PredictiveProportion;
        if (Math.Abs(sum - 1.0) > 1e-6) return false;

        return true;
    }
}